#nullable enable

using System;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    /// <summary>Изолированный показ экспортированной шкатулки в прозрачном буфере интерфейса.</summary>
    public sealed class ChestModelPreview : MonoBehaviour
    {
        private static int _serial;
        private RawImage? _image;
        private GameObject? _scene;
        private GameObject? _model;
        private Camera? _camera;
        private Light? _light;
        private Material? _material;
        private RenderTexture? _target;
        private AnimationClip? _open;
        private AnimationClip? _calm;
        private Transform? _socket;
        private bool _small;
        private bool _configured;

        /// <summary>Точка награды в мировой системе Canvas с учётом положения и размера изображения.</summary>
        public Vector3 Mouth
        {
            get
            {
                if (_camera == null || _socket == null || _image == null) { return transform.position; }
                var p = _camera.WorldToViewportPoint(_socket.position);
                var rect = _image.rectTransform.rect;
                return _image.rectTransform.TransformPoint(new Vector3(rect.xMin + rect.width * p.x, rect.yMin + rect.height * p.y));
            }
        }

        /// <summary>Подготовить показ нужного LOD; материалы и клипы берутся из Resources.</summary>
        public void Configure(bool small)
        {
            _small = small;
            _configured = true;
            CreateScene();
        }

        private void OnEnable()
        {
            if (_configured && _scene == null) { CreateScene(); }
        }

        private void CreateScene()
        {
            _image = GetComponent<RawImage>();
            var path = _small ? "Chest/knitted_chest_LOD1" : "Chest/knitted_chest";
            var prefab = Resources.Load<GameObject>(path);
            var shader = Resources.Load<Shader>("Chest/Shaders/ChestMaterial");
            var baseMap = Resources.Load<Texture2D>("Chest/Textures/chest_basecolor");
            var normal = Resources.Load<Texture2D>("Chest/Textures/chest_normal");
            var orm = Resources.Load<Texture2D>("Chest/Textures/chest_orm");
            foreach (var clip in Resources.LoadAll<AnimationClip>(path))
            {
                if (clip.name == "Open") { _open = clip; }
                if (clip.name == "OpenCalm") { _calm = clip; }
            }
            if (prefab == null || shader == null || baseMap == null || normal == null || orm == null || _open == null || _calm == null || _image == null)
            {
                Debug.LogError("Chest preview: FBX, clips, shader or textures are missing. Check Chest import settings.");
                return;
            }

            _scene = new GameObject("Chest preview scene");
            _scene.hideFlags = HideFlags.HideAndDontSave;
            _scene.transform.position = new Vector3(++_serial * 30f, 0, 0);
            _model = Instantiate(prefab, _scene.transform, false);
            foreach (var tr in _model.GetComponentsInChildren<Transform>(true))
            {
                tr.gameObject.layer = 30;
                if (tr.name == "RewardSocket") { _socket = tr; }
            }
            if (_socket == null) { Debug.LogError("Chest preview: RewardSocket is missing in the imported FBX."); }
            _material = new Material(shader);
            _material.SetTexture("_MainTex", baseMap);
            _material.SetTexture("_BumpMap", normal);
            _material.SetTexture("_ORM", orm);
            var renderers = _model.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers) { renderer.sharedMaterial = _material; }
            if (renderers.Length == 0) { Debug.LogError("Chest preview: imported FBX has no renderers."); return; }
            _open.SampleAnimation(_model, 0f);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) { bounds.Encapsulate(renderer.bounds); }
            var extent = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(_scene.transform, false);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.orthographicSize = extent * 0.8f;
            _camera.nearClipPlane = 0.01f;
            _camera.farClipPlane = extent * 10f;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << 30;
            _camera.allowHDR = false;
            _camera.allowMSAA = true;
            var center = bounds.center + Vector3.up * extent * 0.12f;
            cameraObject.transform.position = center + new Vector3(2.8f, 2.2f, -4.5f).normalized * extent * 3f;
            cameraObject.transform.LookAt(center);
            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(_scene.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
            _light = lightObject.AddComponent<Light>();
            _light.type = LightType.Directional;
            _light.cullingMask = 1 << 30;
            _light.intensity = 1.25f;
            _light.enabled = false;
            CreateTarget();
            Render();
        }

        private void CreateTarget()
        {
            if (_image == null || _camera == null) { return; }
            var rect = _image.rectTransform.rect;
            var scale = _image.rectTransform.lossyScale;
            var width = Mathf.Clamp(Mathf.CeilToInt(rect.width * Mathf.Abs(scale.x)), 64, 512);
            var height = Mathf.Clamp(Mathf.CeilToInt(rect.height * Mathf.Abs(scale.y)), 64, 512);
            var descriptor = new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 16)
            {
                msaaSamples = 4
            };
            descriptor.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
            _target = new RenderTexture(descriptor);
            _target.Create();
            _camera.targetTexture = _target;
            _camera.aspect = (float)width / height;
            _image.texture = _target;
        }

        private void LateUpdate()
        {
            if (_target != null && !_target.IsCreated()) { _target.Create(); Render(); }
        }

        private void Render()
        {
            if (_camera == null || _light == null || _target == null) { return; }
            _light.enabled = true;
            _camera.Render();
            _light.enabled = false;
        }

        /// <summary>Прокрутить исходный клип с управлением временем общим планировщиком.</summary>
        public bool Open(Action done)
        {
            var clip = Tweens.Calm ? _calm : _open;
            if (clip == null || _model == null) { Debug.LogError("Chest preview: cannot play missing clip."); return false; }
            var model = _model;
            Tweens.Kill(this, 61);
            if (Tweens.Calm)
            {
                clip.SampleAnimation(model, clip.length);
                Render();
                done();
                return true;
            }

            Tweens.Run(this, 0.62f, t =>
            {
                if (model == null) { return; }
                // Latch lifts, holds briefly, then the hinged lid opens in one quick sweep.
                var progress = t < 0.30f
                    ? 0.34f * Ease.OutCubic(t / 0.30f)
                    : t < 0.43f
                        ? 0.34f
                        : Mathf.Lerp(0.34f, 1f, Ease.OutCubic((t - 0.43f) / 0.57f));
                clip.SampleAnimation(model, progress * clip.length);
                Render();
            }, null, done, channel: 61);
            return true;
        }

        public bool FinishOpen()
        {
            var clip = Tweens.Calm ? _calm : _open;
            if (clip == null || _model == null) { return false; }
            Tweens.Kill(this, 61);
            clip.SampleAnimation(_model, clip.length);
            Render();
            return true;
        }

        private void OnDisable() { Release(); }
        private void OnDestroy() { Release(); }

        private void Release()
        {
            Tweens.Kill(this);
            if (_image != null) { _image.texture = null; }
            if (_camera != null) { _camera.targetTexture = null; }
            if (_target != null) { _target.Release(); Destroy(_target); _target = null; }
            if (_material != null) { Destroy(_material); _material = null; }
            if (_scene != null) { Destroy(_scene); _scene = null; }
            _camera = null;
            _light = null;
            _model = null;
            _socket = null;
        }
    }
}
