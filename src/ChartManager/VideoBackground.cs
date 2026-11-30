using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ChartManager
{
    /// <summary>
    /// mp4 动态背景：VideoPlayer → RenderTexture → RawImage。
    /// 静音循环播放，不做音频输出。
    /// </summary>
    internal sealed class VideoBackground : MonoBehaviour
    {
        private VideoPlayer _player;
        private RenderTexture _rt;       // 视频原始帧
        private RenderTexture _blurRT;   // 降采样后的模糊帧
        private RawImage _image;
        private int _blurFrame;
        private bool _playing;
        private bool _prepared;
        private float _sampleTimer;
        private readonly Texture2D _sampleTex = null;

        /// <summary>视频平均色变化回调（约每 1.5 秒一次）。</summary>
        public Action<Color> OnAverageColor;

        /// <summary>降采样模糊纹理，供 UI 毛玻璃层使用。</summary>
        public RenderTexture BlurTexture { get { return _blurRT; } }

        public void Setup(string path, RawImage image)
        {
            _image = image;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                Main.Log("video path invalid: " + path);
                return;
            }

            var go = new GameObject("ChartManagerVideoPlayer");
            DontDestroyOnLoad(go);

            _player = go.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = true;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.source = VideoSource.Url;
            _player.url = path;
            _player.prepareCompleted += OnPrepared;
            _player.errorReceived += OnError;
            _player.Prepare();

            Main.Log("video preparing: " + path);
        }

        private void OnPrepared(VideoPlayer vp)
        {
            try
            {
                int w = (int)vp.width;
                int h = (int)vp.height;
                if (w <= 0 || h <= 0) { w = 1280; h = 720; }

                _rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
                _rt.Create();
                vp.targetTexture = _rt;

                // 毛玻璃：32x32 降采样，双线性拉伸后自然变成模糊
                _blurRT = new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32);
                _blurRT.filterMode = FilterMode.Bilinear;
                _blurRT.wrapMode = TextureWrapMode.Clamp;
                _blurRT.Create();

                if (_image != null)
                {
                    _image.texture = _rt;   // 视频保持清晰
                    ApplyAspectFill(w, h);
                }

                _prepared = true;
                vp.Play();
                _playing = true;
                Main.Log("video started " + w + "x" + h);
            }
            catch (Exception e)
            {
                Main.Log("video prepare failed: " + e);
            }
        }

        /// <summary>保持比例填充（裁切多余部分），避免拉伸变形。</summary>
        private void ApplyAspectFill(int vw, int vh)
        {
            if (_image == null) return;
            var rt = _image.rectTransform;
            if (rt.rect.height <= 1f) return;

            float viewAspect = rt.rect.width / rt.rect.height;
            float videoAspect = vw / (float)vh;

            if (videoAspect > viewAspect)
            {
                float scale = viewAspect / videoAspect;
                _image.uvRect = new Rect((1f - scale) * 0.5f, 0f, scale, 1f);
            }
            else
            {
                float scale = videoAspect / viewAspect;
                _image.uvRect = new Rect(0f, (1f - scale) * 0.5f, 1f, scale);
            }
        }

        private void OnError(VideoPlayer vp, string msg)
        {
            Main.Log("video error: " + msg);
        }

        private void Update()
        {
            if (!_playing || _rt == null) return;

            // 每 2 帧刷新一次模糊背景
            _blurFrame++;
            if (_blurRT != null && (_blurFrame & 1) == 0)
            {
                try { Graphics.Blit(_rt, _blurRT); } catch { }
            }

            if (OnAverageColor == null) return;

            _sampleTimer += Time.unscaledDeltaTime;
            if (_sampleTimer < 1.5f) return;
            _sampleTimer = 0f;

            try
            {
                SampleAverageColor();
            }
            catch (Exception e)
            {
                Main.Log("average color sample failed: " + e.Message);
                OnAverageColor = null;
            }
        }

        private void SampleAverageColor()
        {
            const int n = 24;
            var small = RenderTexture.GetTemporary(n, n, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(_rt, small);
                RenderTexture.active = small;

                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, n, n), 0, 0);
                tex.Apply();

                var px = tex.GetPixels();
                Destroy(tex);

                // 亮度加权，压掉过暗/过亮的极端像素
                float r = 0, g = 0, b = 0, wsum = 0;
                for (int i = 0; i < px.Length; i++)
                {
                    float lum = 0.299f * px[i].r + 0.587f * px[i].g + 0.114f * px[i].b;
                    if (lum < 0.04f || lum > 0.96f) continue;
                    float w = 0.25f + lum;
                    r += px[i].r * w;
                    g += px[i].g * w;
                    b += px[i].b * w;
                    wsum += w;
                }

                if (wsum <= 0f) return;
                var avg = new Color(r / wsum, g / wsum, b / wsum, 1f);
                Main.Log("video avg color: " + avg.ToString("F2"));
                OnAverageColor(avg);
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(small);
            }
        }

        public void SetPlaying(bool play)
        {
            if (_player == null || !_prepared) return;
            try
            {
                if (play && !_playing) { _player.Play(); _playing = true; }
                else if (!play && _playing) { _player.Pause(); _playing = false; }
            }
            catch (Exception e)
            {
                Main.Log("video play toggle failed: " + e.Message);
            }
        }

        private void OnDestroy()
        {
            try
            {
                if (_player != null)
                {
                    _player.Stop();
                    Destroy(_player.gameObject);
                }
            }
            catch { }

            try
            {
                if (_blurRT != null)
                {
                    _blurRT.Release();
                    Destroy(_blurRT);
                }
            }
            catch { }

            try
            {
                if (_rt != null)
                {
                    _rt.Release();
                    Destroy(_rt);
                }
            }
            catch { }
        }
    }
}
