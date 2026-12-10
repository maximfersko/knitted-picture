#!/usr/bin/env python3
"""Вырез предметного листа 4x3 в RGBA по процедуре из docs/HANDOFF.md.

    python3 tools/icon/cutout_item_sheet.py ВХОД.png ВЫХОД.png [--report отчёт.md]

Способ:
  1. Оцениваем локальный цвет льна: медиана блоков 16x16 по пикселям, близким
     к общему фону, с интерполяцией под предметами и размытием. Тень в оценку
     не попадает, поэтому «локальный лён» не темнеет вместе с контактной тенью.
  2. Заливка от границы листа, 4-связность. Пиксель считается фоном, если он
     близок к локальному льну (текстура ткани) либо похож на мягкую тень:
     заметно темнее льна, гладкий (низкий высокочастотный отклик), не сидит
     на сильном краю и сохраняет тёплый сдвиг льна. Тень в альфу не запекается.
  3. Замкнутые области чистого льна внутри силуэта (окно ручки корзинки, ушко
     ключа, дужка замка, проёмы ручек кубка) распознаются по гладкости и цвету
     и тоже становятся прозрачными. Кремовые предметы (лён в пяльцах, страницы
     книги, плетение корзинки) от них отличаются более выраженной фактурой.
  4. Маска 0/1 размывается на 1 пиксель; край очищается от цвета льна
     обратным альфа-смешением, у самых прозрачных пикселей цвет берётся
     у ближайшего плотного пикселя.
  5. Печатает метрики приёмки по 12 ячейкам, с `--report` пишет markdown.

Зависимости: только Pillow. numpy не нужен.
"""

import argparse
import os
from collections import deque

from PIL import Image, ImageChops, ImageFilter

# Пороги подобраны по листам docs/art/item-icons на льняном фоне.
LINEN_TEX = 30       # расстояние до общего льна, по которому строим поле
BG_TOL = 30          # расстояние до локального льна: чистая ткань
SHADOW_MAX = 260     # максимальное расстояние для мягкой тени
SHADOW_HP = 16       # гладкость тени: высокочастотный отклик
SHADOW_EDGE = 60     # сильный край объекта не пересекаем
SHADOW_RG = 60       # цветная тень может уходить в розовый (камень)
SHADOW_GB = 13       # сверху ограничиваем: крем предметов заметно желтее льна
SHADOW_GB_MIN = -70  # снизу: синие и фиолетовые грани предмета холоднее тени
SHADOW_MIN_LUM = 90000   # тень светлая; тёмные грани предмета не трогаем
PEEL_HP = 7          # добивка тени у самого края: ещё более гладкие пиксели
PEEL_GB = 15         # и не кремовые
PEEL_LUM = 2500      # тень заметно темнее льна
MASK_BLUR = 0.7      # размытие маски, около 1 пикселя
WINDOW_MIN = 200     # минимальная площадь окна фона внутри силуэта
SPECK_MIN = 12       # мусорные островки меньше этого убираем
EDGE_OPAQUE = 0.20   # ниже этой альфы цвет берём у соседа

CELL_NAMES = (
    "Book", "Basket", "Hoop", "Trophy",
    "SilverMedal", "GoldMedal", "Key", "Lock",
    "Gem", "Knot", "Snowflake", "Link",
)

LIGHT_BG = (244, 236, 220)   # #F4ECDC
DARK_BG = (26, 26, 30)       # #1A1A1E


def dist(a, b):
    return ((a[0] - b[0]) ** 2 + (a[1] - b[1]) ** 2 + (a[2] - b[2]) ** 2) ** 0.5


def luminance(c):
    return c[0] * 299 + c[1] * 587 + c[2] * 114


def median(values):
    ordered = sorted(values)
    return ordered[len(ordered) // 2]


def linen_color(pixels, width, height):
    """Общий цвет льна по внешнему кольцу листа."""
    ring = []
    for x in range(0, width, 2):
        for y in list(range(0, 8)) + list(range(height - 8, height)):
            ring.append(pixels[x, y])
    for y in range(0, height, 2):
        for x in list(range(0, 8)) + list(range(width - 8, width)):
            ring.append(pixels[x, y])
    return (median([c[0] for c in ring]),
            median([c[1] for c in ring]),
            median([c[2] for c in ring]))


def color_field(pixels, sampled, width, height, base, block=16):
    """Гладкое поле цвета: медианы блоков по годным пикселям и интерполяция пустот."""
    gw = (width + block - 1) // block
    gh = (height + block - 1) // block
    grid = [[None] * gw for _ in range(gh)]
    for by in range(gh):
        for bx in range(gw):
            samples = []
            for y in range(by * block, min(by * block + block, height)):
                for x in range(bx * block, min(bx * block + block, width)):
                    if sampled[y * width + x]:
                        samples.append(pixels[x, y])
            if len(samples) >= 20:
                grid[by][bx] = (median([c[0] for c in samples]),
                                median([c[1] for c in samples]),
                                median([c[2] for c in samples]))
    while True:
        missing = []
        for by in range(gh):
            for bx in range(gw):
                if grid[by][bx] is not None:
                    continue
                acc = [0, 0, 0]
                count = 0
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        ny, nx = by + dy, bx + dx
                        if 0 <= ny < gh and 0 <= nx < gw and grid[ny][nx] is not None:
                            c = grid[ny][nx]
                            acc[0] += c[0]
                            acc[1] += c[1]
                            acc[2] += c[2]
                            count += 1
                if count:
                    missing.append((by, bx, (acc[0] // count, acc[1] // count, acc[2] // count)))
        if not missing:
            break
        for by, bx, color in missing:
            grid[by][bx] = color
    small = Image.new("RGB", (gw, gh))
    target = small.load()
    for by in range(gh):
        for bx in range(gw):
            target[bx, by] = grid[by][bx] or base
    return small.resize((width, height), Image.BILINEAR).filter(ImageFilter.GaussianBlur(24))


def linen_field(pixels, width, height, base):
    """Поле чистого льна: только пиксели, близкие к общему цвету ткани."""
    sampled = bytearray(1 if dist(pixels[x, y], base) < LINEN_TEX else 0
                        for y in range(height) for x in range(width))
    return color_field(pixels, sampled, width, height, base)


def flood_from_border(like, width, height):
    """4-связная заливка фона от рамки листа."""
    filled = bytearray(width * height)
    queue = deque()

    def seed(index):
        if like[index] and not filled[index]:
            filled[index] = 1
            queue.append(index)

    for x in range(width):
        seed(x)
        seed((height - 1) * width + x)
    for y in range(height):
        seed(y * width)
        seed(y * width + width - 1)
    while queue:
        index = queue.popleft()
        x = index % width
        y = index // width
        if x > 0:
            seed(index - 1)
        if x < width - 1:
            seed(index + 1)
        if y > 0:
            seed(index - width)
        if y < height - 1:
            seed(index + width)
    return filled


def components(mask, width, height, min_area=1):
    """Связные 4-компоненты по маске; возвращает списки индексов."""
    seen = bytearray(width * height)
    result = []
    for start in range(width * height):
        if not mask[start] or seen[start]:
            continue
        seen[start] = 1
        stack = [start]
        points = []
        while stack:
            index = stack.pop()
            points.append(index)
            x = index % width
            y = index // width
            for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                if 0 <= nx < width and 0 <= ny < height:
                    nxt = ny * width + nx
                    if mask[nxt] and not seen[nxt]:
                        seen[nxt] = 1
                        stack.append(nxt)
        if len(points) >= min_area:
            result.append(points)
    return result


def cutout(source_path, output_path, report_path=None):
    image = Image.open(source_path).convert("RGB")
    width, height = image.size
    if width % 4 or height % 3:
        raise SystemExit("Размер листа должен делиться на 4 по ширине и на 3 по высоте: %dx%d" % (width, height))
    pixels = image.load()

    base = linen_color(pixels, width, height)
    field = linen_field(pixels, width, height, base)
    field_pixels = field.load()

    high = ImageChops.difference(image, image.filter(ImageFilter.GaussianBlur(1.5)))
    red, green, blue = high.split()
    high = ImageChops.lighter(ImageChops.lighter(red, green), blue)
    high_pixels = high.load()

    gray = image.convert("L")
    edge = None
    for shift in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        diff = ImageChops.difference(gray, ImageChops.offset(gray, shift[0], shift[1]))
        edge = diff if edge is None else ImageChops.lighter(edge, diff)
    edge = edge.filter(ImageFilter.MaxFilter(3))
    edge_pixels = edge.load()

    like = bytearray(width * height)
    for y in range(height):
        row = y * width
        for x in range(width):
            c = pixels[x, y]
            local = field_pixels[x, y]
            d = dist(c, local)
            if d < BG_TOL:
                like[row + x] = 1
                continue
            if d >= SHADOW_MAX or high_pixels[x, y] > SHADOW_HP or edge_pixels[x, y] >= SHADOW_EDGE:
                continue
            if luminance(c) >= luminance(local) - 200 or luminance(c) < SHADOW_MIN_LUM:
                continue
            if not -10 <= (c[0] - c[1]) - (local[0] - local[1]) <= SHADOW_RG:
                continue
            if not SHADOW_GB_MIN <= (c[1] - c[2]) - (local[1] - local[2]) <= SHADOW_GB:
                continue
            like[row + x] = 1

    filled = flood_from_border(like, width, height)

    # Добиваем тонкую тень, прилипшую к силуэту: гладкие тёмные пиксели рядом
    # с предметом, не кремовые. Идём от края предмета вглубь тени.
    PEEL_DEPTH = 5
    depth = bytearray(width * height)
    queue = deque()
    for i in range(width * height):
        if filled[i]:
            continue
        x = i % width
        y = i // width
        if ((x > 0 and filled[i - 1]) or (x < width - 1 and filled[i + 1])
                or (y > 0 and filled[i - width]) or (y < height - 1 and filled[i + width])):
            depth[i] = 1
            queue.append(i)
    while queue:
        i = queue.popleft()
        if filled[i]:
            continue
        x = i % width
        y = i // width
        c = pixels[x, y]
        local = field_pixels[x, y]
        if (high_pixels[x, y] > PEEL_HP or dist(c, local) >= SHADOW_MAX
                or not SHADOW_GB_MIN <= (c[1] - c[2]) - (local[1] - local[2]) <= PEEL_GB
                or luminance(c) >= luminance(local) - PEEL_LUM
                or luminance(c) < SHADOW_MIN_LUM):
            continue
        filled[i] = 1
        if depth[i] >= PEEL_DEPTH:
            continue
        for nxt, ok in ((i - 1, x > 0), (i + 1, x < width - 1),
                        (i - width, y > 0), (i + width, y < height - 1)):
            if ok and not filled[nxt] and not depth[nxt]:
                depth[nxt] = depth[i] + 1
                queue.append(nxt)

    # Окна чистого льна внутри силуэта: гладкие, цвет совпадает с тканью.
    base_rg = base[0] - base[1]
    base_gb = base[1] - base[2]
    window_count = 0
    enclosed = bytes(1 if like[i] and not filled[i] else 0 for i in range(width * height))
    for points in components(enclosed, width, height, WINDOW_MIN):
        distances = sorted(dist(pixels[p % width, p // width], field_pixels[p % width, p // width]) for p in points)
        smooth = sorted(high_pixels[p % width, p // width] for p in points)
        rg = median([pixels[p % width, p // width][0] - pixels[p % width, p // width][1] for p in points])
        gb = median([pixels[p % width, p // width][1] - pixels[p % width, p // width][2] for p in points])
        if (distances[len(distances) // 2] <= 15 and smooth[int(len(smooth) * 0.75)] <= 8
                and abs(rg - base_rg) <= 7 and abs(gb - base_gb) <= 7):
            window_count += 1
            for p in points:
                filled[p] = 1

    # Мусорные островки предмета убираем в фон.
    object_mask = bytes(0 if filled[i] else 1 for i in range(width * height))
    for points in components(object_mask, width, height, 1):
        if len(points) < SPECK_MIN:
            for p in points:
                filled[p] = 1

    # Цвет фона под краем: лён или уже убранная тень. Им разбавляем край,
    # иначе на тёмной подложке остаётся светлая кайма, на светлой — тёмная.
    back_field = color_field(pixels, filled, width, height, base)
    back_pixels = back_field.load()

    mask = Image.new("L", (width, height))
    mask_pixels = mask.load()
    for i in range(width * height):
        mask_pixels[i % width, i // width] = 0 if filled[i] else 255
    mask = mask.filter(ImageFilter.GaussianBlur(MASK_BLUR))
    alpha = mask.load()

    # Цвет края без льна: обратное альфа-смешение, у самых прозрачных — сосед.
    output = Image.new("RGBA", (width, height))
    result = output.load()
    for y in range(height):
        for x in range(width):
            a = alpha[x, y]
            if a == 0:
                result[x, y] = (0, 0, 0, 0)
                continue
            c = pixels[x, y]
            if a < 250:
                share = a / 255.0
                if share < EDGE_OPAQUE:
                    near = None
                    for radius in range(1, 4):
                        for dy in range(-radius, radius + 1):
                            for dx in range(-radius, radius + 1):
                                nx, ny = x + dx, y + dy
                                if 0 <= nx < width and 0 <= ny < height and alpha[nx, ny] >= 230:
                                    near = pixels[nx, ny]
                                    break
                            if near:
                                break
                        if near:
                            break
                    c = near if near else c
                else:
                    local = back_pixels[x, y]
                    inverse = 1.0 - share
                    c = tuple(max(0, min(255, int((c[k] - inverse * local[k]) / share))) for k in range(3))
            result[x, y] = (c[0], c[1], c[2], a)

    output.save(output_path)
    print("записано:", output_path)
    print("окон льна вычищено:", window_count)

    cells = metrics(output, image, field, width, height)
    print_table(cells)
    if report_path:
        write_report(report_path, source_path, output_path, cells)
        print("отчёт:", report_path)
    return cells


def metrics(output, source, field, width, height):
    """Метрики приёмки по ячейкам 4x3."""
    out = output.load()
    src = source.load()
    linen_pixels = field.load()
    cw, ch = width // 4, height // 3
    rows = []
    for cell in range(12):
        cx, cy = (cell % 4) * cw, (cell // 4) * ch
        opaque = solid = semi = light_semi = linen_semi = 0
        minx, miny, maxx, maxy = cw, ch, -1, -1
        for y in range(ch):
            for x in range(cw):
                a = out[cx + x, cy + y][3]
                if a == 0:
                    continue
                opaque += 1
                if a >= 250:
                    solid += 1
                else:
                    semi += 1
                    c = out[cx + x, cy + y]
                    if luminance(c) >= 205000:
                        light_semi += 1
                    if dist(c, linen_pixels[cx + x, cy + y]) < 40:
                        linen_semi += 1
                minx = min(minx, x)
                maxx = max(maxx, x)
                miny = min(miny, y)
                maxy = max(maxy, y)

        seen = [[False] * cw for _ in range(ch)]
        holes = []
        windows = []
        for y in range(ch):
            for x in range(cw):
                if seen[y][x] or out[cx + x, cy + y][3] != 0:
                    continue
                stack = [(x, y)]
                seen[y][x] = True
                points = []
                touch = False
                while stack:
                    qx, qy = stack.pop()
                    points.append((qx, qy))
                    if qx in (0, cw - 1) or qy in (0, ch - 1):
                        touch = True
                    for nx, ny in ((qx - 1, qy), (qx + 1, qy), (qx, qy - 1), (qx, qy + 1)):
                        if 0 <= nx < cw and 0 <= ny < ch and not seen[ny][nx] and out[cx + nx, cy + ny][3] == 0:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
                if touch or len(points) < 20:
                    continue
                colors = [src[cx + px, cy + py] for px, py in points]
                med = (median([c[0] for c in colors]), median([c[1] for c in colors]), median([c[2] for c in colors]))
                # окно фона — это лён под тем же светом; дефект — цвет предмета
                if dist(med, linen_pixels[cx + points[0][0], cy + points[0][1]]) < 45:
                    windows.append(len(points))
                else:
                    holes.append(len(points))

        margin = min(minx, miny, cw - 1 - maxx, ch - 1 - maxy)
        rows.append(dict(
            cell=cell,
            name=CELL_NAMES[cell],
            coverage=opaque * 100.0 / (cw * ch),
            solid=solid * 100.0 / (cw * ch),
            margin=margin,
            bbox=(minx, miny, maxx, maxy),
            windows=sorted(windows, reverse=True),
            holes=sorted(holes, reverse=True),
            semi=semi,
            light_semi=light_semi * 100.0 / max(1, semi),
            linen_semi=linen_semi * 100.0 / max(1, semi),
        ))
    return rows


def print_table(cells):
    print()
    print("%4s %-12s %6s %6s %6s %-20s %-18s %-10s %8s" % (
        "cell", "item", "cover%", "solid%", "margin", "bbox", "windows/holes", "lightSemi", "linenSemi"))
    for m in cells:
        spans = "%s / %s" % (
            ",".join(str(v) for v in m["windows"]) or "-",
            ",".join(str(v) for v in m["holes"]) or "-")
        print("%4d %-12s %6.1f %6.1f %6d %-20s %-18s %9.2f%% %8.2f%%" % (
            m["cell"], m["name"], m["coverage"], m["solid"], m["margin"],
            "%d,%d-%d,%d" % m["bbox"], spans, m["light_semi"], m["linen_semi"]))
    print()
    for m in cells:
        flags = []
        if not 20.0 <= m["coverage"] <= 60.0:
            flags.append("покрытие вне 20-60%")
        if m["margin"] < 8:
            flags.append("запас до края ячейки <8 px")
        if m["holes"]:
            flags.append("дыры: %d" % len(m["holes"]))
        if m["linen_semi"] >= 2.0:
            flags.append("лён в полупрозрачном крае: %.2f%%" % m["linen_semi"])
        if flags:
            print("ячейка %2d %-12s: %s" % (m["cell"], m["name"], "; ".join(flags)))
    print()


def write_report(path, source_path, output_path, cells):
    lines = [
        "# Вырез листа `%s`" % os.path.basename(output_path),
        "",
        "Источник: `%s`. Выход: `%s`. Скрипт: `tools/icon/cutout_item_sheet.py`." % (
            source_path.replace(os.sep, "/"), output_path.replace(os.sep, "/")),
        "",
        "Метрики рассчитаны по PNG, не в Unity. Сетка 4x3, ячейка 362x362, порядок ячеек как в `ItemIcons.Source`.",
        "",
        "| Ячейка | Предмет | Покрытие | Плотные | Запас | Окна льна | Дыры | Светлые в крае | Лён в крае |",
        "| --- | --- | --- | --- | --- | --- | --- | --- | --- |",
    ]
    for m in cells:
        lines.append("| %d | %s | %.1f%% | %.1f%% | %d px | %s | %s | %.2f%% | %.2f%% |" % (
            m["cell"], m["name"], m["coverage"], m["solid"], m["margin"],
            ",".join(str(v) for v in m["windows"]) or "-",
            ",".join(str(v) for v in m["holes"]) or "-",
            m["light_semi"], m["linen_semi"]))
    lines += [
        "",
        "Покрытие — доля пикселей ячейки с альфой больше нуля; плотные — с альфой 250 и выше.",
        "Окна льна — замкнутые области чистого льна (проём ручки корзинки, ушко ключа, дужка замка,",
        "проёмы ручек кубка), они намеренно прозрачны. Дыры — замкнутые прозрачные области цвета предмета.",
        "Светлые в крае — доля полупрозрачных пикселей с яркостью 205 и выше; у кремовых предметов это",
        "нормальный цвет самого предмета. Лён в крае — доля полупрозрачных пикселей, близких к цвету льна;",
        "это мера ореола.",
        "",
        "## Ограничения",
        "",
        "- Мат жёсткий: полупрозрачность самих предметов не восстанавливается. Лёд получается плотным",
        "  морозным панцирем, а не стеклом с просвечивающим льном.",
        "- Цветная контактная тень (розовая у камня, красная у узла) частично остаётся тонкой полосой",
        "  у нижней кромки: она совпадает по цвету с предметом и не отличается от него заливкой.",
        "- Запас до края ячейки задан композицией референса; мат его не увеличивает.",
        "",
    ]
    with open(path, "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines))


def main():
    parser = argparse.ArgumentParser(description="Вырез предметного листа 4x3 в RGBA")
    parser.add_argument("source", help="входной лист PNG")
    parser.add_argument("output", help="выходной лист PNG с альфой")
    parser.add_argument("--report", help="куда записать markdown с метриками")
    args = parser.parse_args()
    cutout(args.source, args.output, args.report)


if __name__ == "__main__":
    main()
