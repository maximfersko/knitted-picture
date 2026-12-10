#nullable enable

using System.Collections.Generic;
using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Загружает созданные в Blender предметы и назначает им общий атлас материалов.</summary>
    internal sealed class ChestRewardModels
    {
        private readonly GameObject? _prefab;
        private readonly Shader _shader;
        private readonly Texture2D? _base;
        private readonly Texture2D? _normal;
        private readonly Texture2D? _orm;
        private readonly List<Material> _materials = new List<Material>();

        public ChestRewardModels(Shader shader)
        {
            _shader = shader;
            _prefab = Resources.Load<GameObject>("Chest/Rewards/knitted_rewards");
            _base = Resources.Load<Texture2D>("Chest/Rewards/Textures/rewards_basecolor");
            _normal = Resources.Load<Texture2D>("Chest/Rewards/Textures/rewards_normal");
            _orm = Resources.Load<Texture2D>("Chest/Rewards/Textures/rewards_orm");
            if (_prefab == null || _base == null || _normal == null || _orm == null)
            {
                Debug.LogError("Chest rewards: authored FBX or atlas maps are missing.");
            }
        }

        /// <summary>Создать монету либо конкретный бустер из экспортированного FBX.</summary>
        public GameObject? Booster(BoosterType? type)
        {
            var name = type switch
            {
                BoosterType.Scissors => "Scissors",
                BoosterType.Slot => "Slot",
                BoosterType.Undo => "Undo",
                BoosterType.Time => "Time",
                _ => "Coin",
            };
            return Create(name, null, false);
        }

        /// <summary>Создать моток с цветами, видом и золотым состоянием выбранной пряжи.</summary>
        public GameObject? Yarn(YarnInfo yarn, bool golden) => Create("Yarn", yarn, golden);

        private GameObject? Create(string name, YarnInfo? yarn, bool golden)
        {
            var item = name switch
            {
                "Scissors" => ItemIcon.Scissors,
                "Slot" => ItemIcon.Slot,
                "Undo" => ItemIcon.Undo,
                "Time" => ItemIcon.Time,
                "Yarn" => ItemIcon.Yarn,
                _ => ItemIcon.Coin,
            };
            if (ItemIcons.TryGet(item, out var sprite) && sprite != null &&
                (yarn == null || sprite.texture.isReadable))
            {
                if (yarn != null)
                {
                    // Золото читается только смешением: у Plain второй цвет не участвует, а FBX красил _YarnB в Coin.
                    sprite = ItemIcons.Yarn(Palette.Hex(yarn.Hex), golden ? Palette.Coin : Palette.Hex(yarn.Hex2),
                        golden ? YarnLook.Melange : yarn.Look, () => sprite!);
                }
                var picture = new GameObject("Reward " + name) { layer = 29 };
                var renderer = picture.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                var extent = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                picture.transform.localScale = Vector3.one * (76f / Mathf.Max(extent, 0.001f));
                return picture;
            }
            if (_prefab == null || _base == null || _normal == null || _orm == null) { return null; }
            var wrapper = new GameObject("Reward " + name);
            wrapper.layer = 29;
            var model = Object.Instantiate(_prefab, wrapper.transform, false);
            Renderer? selected = null;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.layer = 29;
                renderer.enabled = renderer.name == name;
                if (renderer.enabled) { selected = renderer; }
            }
            if (selected == null)
            {
                Debug.LogError("Chest rewards: missing FBX object " + name);
                Object.Destroy(wrapper);
                return null;
            }
            var material = new Material(_shader);
            material.SetTexture("_MainTex", _base);
            material.SetTexture("_BumpMap", _normal);
            material.SetTexture("_ORM", _orm);
            material.SetFloat("_Opacity", 1f);
            if (yarn != null)
            {
                var primary = Palette.Hex(yarn.Hex);
                var secondary = yarn.Look == YarnLook.Plain ? primary : Palette.Hex(yarn.Hex2);
                material.SetColor("_YarnA", primary);
                material.SetColor("_YarnB", golden ? Palette.Coin : secondary);
                material.SetFloat("_Look", (float)yarn.Look);
            }
            _materials.Add(material);
            selected.sharedMaterial = material;
            var bounds = selected.bounds;
            var size = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (size <= 0.00001f)
            {
                Debug.LogError("Chest rewards: empty bounds for " + name);
                Object.Destroy(wrapper);
                return null;
            }
            model.transform.localScale *= 76f / size;
            bounds = selected.bounds;
            model.transform.localPosition -= wrapper.transform.InverseTransformVector(bounds.center - wrapper.transform.position);
            return wrapper;
        }

        /// <summary>Освободить только созданные материалы; геометрия и атлас общие Resources.</summary>
        public void Dispose()
        {
            foreach (var material in _materials) { Object.Destroy(material); }
            _materials.Clear();
        }
    }
}
