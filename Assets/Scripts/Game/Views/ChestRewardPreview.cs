#nullable enable

using System.Collections.Generic;
using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>Одна камера для предметов, летящих между сундуком, выбором и лотком.</summary>
    public sealed class ChestRewardPreview : MonoBehaviour
    {
        private static int _serial;
        private RawImage? _image;
        private GameObject? _scene;
        private Camera? _camera;
        private Light? _light;
        private RenderTexture? _target;
        private ChestRewardModels? _models;
        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly Dictionary<GameObject, Vector3> _positions = new Dictionary<GameObject, Vector3>();
        private readonly Dictionary<GameObject, Renderer> _renderers = new Dictionary<GameObject, Renderer>();
        private bool _configured;
        private bool _dirty;
        private int _nextOrder;

        public void Configure()
        {
            _configured = true;
            CreateScene();
        }

        private void OnEnable() { if (_configured && _scene == null) { CreateScene(); } }

        private void CreateScene()
        {
            _image = GetComponent<RawImage>();
            var shader = Resources.Load<Shader>("Chest/Shaders/RewardMaterial");
            if (_image == null || shader == null || !shader.isSupported) { Debug.LogError("Chest rewards: missing image or unsupported shader."); return; }
            _models = new ChestRewardModels(shader);
            _scene = new GameObject("Reward preview scene") { hideFlags = HideFlags.HideAndDontSave };
            _scene.transform.position = new Vector3(++_serial * 2000f, 0, 0);
            var cam = new GameObject("Camera"); cam.transform.SetParent(_scene.transform, false);
            cam.transform.localPosition = new Vector3(0, 0, -1000);
            _camera = cam.AddComponent<Camera>();
            _camera.enabled = false; _camera.orthographic = true;
            _camera.nearClipPlane = 0.1f; _camera.farClipPlane = 1800f;
            _camera.clearFlags = CameraClearFlags.SolidColor; _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << 29; _camera.allowHDR = false; _camera.allowMSAA = false;
            var lightObject = new GameObject("Light"); lightObject.transform.SetParent(_scene.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(46, -36, 0);
            _light = lightObject.AddComponent<Light>(); _light.type = LightType.Directional;
            _light.cullingMask = 1 << 29; _light.intensity = 0.90f; _light.enabled = false;
            RecreateTarget();
        }

        /// <summary>Ограничить область полёта или неподвижный ряд без изменения мировых поз предметов.</summary>
        public void SetArea(float x, float y, float width, float height)
        {
            if (_image == null) { return; }
            Ui.Place(_image.rectTransform, x, y, width, height);
            foreach (var pair in _positions)
            {
                if (pair.Key == null) { continue; }
                var local = _image.rectTransform.InverseTransformPoint(pair.Value);
                var center = _image.rectTransform.rect.center;
                pair.Key.transform.localPosition = new Vector3(local.x - center.x, local.y - center.y, 0);
            }
            RecreateTarget();
        }

        private void RecreateTarget()
        {
            if (_image == null || _camera == null) { return; }
            if (_target != null)
            {
                _camera.targetTexture = null; _image.texture = null;
                _target.Release(); Destroy(_target); _target = null;
            }
            var rect = _image.rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) { return; }
            var scale = _image.rectTransform.lossyScale;
            var factor = Mathf.Min(1f, 512f / Mathf.Max(rect.width * Mathf.Abs(scale.x), rect.height * Mathf.Abs(scale.y)));
            var width = Mathf.Clamp(Mathf.CeilToInt(rect.width * Mathf.Abs(scale.x) * factor), 64, 512);
            var height = Mathf.Clamp(Mathf.CeilToInt(rect.height * Mathf.Abs(scale.y) * factor), 64, 512);
            _target = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32); _target.Create();
            _camera.targetTexture = _target; _camera.aspect = rect.width / rect.height;
            _camera.orthographicSize = rect.height / 2f;
            _image.texture = _target;
            _dirty = true;
        }

        /// <summary>Создать предмет в координатах изображения.</summary>
        public GameObject? Booster(BoosterType? type)
        {
            if (_models == null || _scene == null || _target == null || !_target.IsCreated()) { return null; }
            var obj = _models.Booster(type);
            return obj == null ? null : Add(obj);
        }

        public GameObject? Yarn(YarnInfo info, bool golden)
        {
            if (_models == null || _scene == null || _target == null || !_target.IsCreated()) { return null; }
            var obj = _models.Yarn(info, golden);
            return obj == null ? null : Add(obj);
        }

        private GameObject Add(GameObject obj)
        {
            obj.transform.SetParent(_scene!.transform, false);
            _objects.Add(obj);
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) { continue; }
                // Порядок отрисовки задан порядком создания: новая награда ложится поверх прежних.
                renderer.sortingOrder = ++_nextOrder;
                _renderers[obj] = renderer;
                break;
            }
            _dirty = true;
            return obj;
        }

        /// <summary>Перенести предмет из мировых координат Canvas и перерисовать буфер.</summary>
        public void Position(GameObject obj, Vector3 world, float size = 1f, float angle = 0f)
        {
            if (_image == null) { return; }
            _positions[obj] = world;
            var local = _image.rectTransform.InverseTransformPoint(world);
            var center = _image.rectTransform.rect.center;
            obj.transform.localPosition = new Vector3(local.x - center.x, local.y - center.y, 0);
            if (obj.TryGetComponent<SpriteRenderer>(out var sprite))
            {
                var extent = Mathf.Max(sprite.sprite.bounds.size.x, sprite.sprite.bounds.size.y);
                obj.transform.localScale = Vector3.one * (76f * size / Mathf.Max(extent, 0.001f));
                obj.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            else
            {
                obj.transform.localScale = Vector3.one * size;
                obj.transform.localRotation = Quaternion.Euler(-70, -24, angle);
            }
            _dirty = true;
        }

        /// <summary>Последняя мировая позиция для прерываемого движения.</summary>
        public Vector3 WorldPosition(GameObject obj) => _positions.TryGetValue(obj, out var position) ? position : transform.position;

        /// <summary>Прозрачность последовательно исчезающего предмета без сжатия.</summary>
        public void Opacity(GameObject obj, float opacity)
        {
            if (obj.TryGetComponent<SpriteRenderer>(out var sprite))
            {
                sprite.color = Palette.WithAlpha(Color.white, opacity);
                _dirty = true;
                return;
            }
            if (_renderers.TryGetValue(obj, out var renderer) && renderer != null && renderer.sharedMaterial != null)
            {
                renderer.sharedMaterial.SetFloat("_Opacity", opacity);
            }
            _dirty = true;
        }

        public void Remove(GameObject? obj)
        {
            if (obj == null) { return; }
            obj.SetActive(false); _objects.Remove(obj); _positions.Remove(obj); _renderers.Remove(obj); Destroy(obj); _dirty = true;
        }

        public void Clear()
        {
            foreach (var obj in _objects) { if (obj != null) { obj.SetActive(false); Destroy(obj); } }
            _objects.Clear(); _positions.Clear(); _renderers.Clear(); _dirty = true;
        }

        private void LateUpdate()
        {
            if (_target != null && !_target.IsCreated()) { _target.Create(); _dirty = true; }
            if (_dirty) { _dirty = false; Render(); }
        }
        private void Render()
        {
            if (_camera == null || _light == null || _target == null) { return; }
            _light.enabled = true; _camera.Render(); _light.enabled = false;
        }

        private void OnDisable() { Release(); }
        private void OnDestroy() { Release(); }
        private void Release()
        {
            Tweens.Kill(this);
            Clear();
            if (_image != null) { _image.texture = null; }
            if (_camera != null) { _camera.targetTexture = null; }
            if (_target != null) { _target.Release(); Destroy(_target); _target = null; }
            _models?.Dispose(); _models = null;
            if (_scene != null) { Destroy(_scene); _scene = null; }
            _camera = null; _light = null;
        }
    }
}
