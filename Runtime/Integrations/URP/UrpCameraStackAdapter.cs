#if UIWIDGETS_URP
using System;
using System.Collections.Generic;
using EgorLin.UIWidgets.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EgorLin.UIWidgets.URP
{
    public interface IBaseCameraProvider
    {
        Camera GetBaseCamera();
    }

    public sealed class UrpCameraStackAdapter : IWindowLifecycleObserver, IDisposable
    {
        private readonly IBaseCameraProvider _baseCameraProvider;
        private readonly List<Camera> _overlayCameras = new List<Camera>();
        private Camera _boundBaseCamera;

        public UrpCameraStackAdapter(IBaseCameraProvider baseCameraProvider = null)
        {
            _baseCameraProvider = baseCameraProvider;
        }

        public void OnScreenCreated(UIScreen screen)
        {
            TryAttach(screen);
        }

        public void OnScreenShowBegin(UIScreen screen)
        {
            TryAttach(screen);
        }

        public void OnScreenHidden(UIScreen screen)
        {
            TryDetach(screen);
        }

        public void OnScreenDestroyed(UIScreen screen)
        {
            TryDetach(screen);
        }

        public void SetBaseCamera(Camera baseCamera)
        {
            if (ReferenceEquals(_boundBaseCamera, baseCamera))
            {
                return;
            }

            DetachAll(_boundBaseCamera);
            _boundBaseCamera = baseCamera;
            RebuildStack();
        }

        public void Dispose()
        {
            DetachAll(_boundBaseCamera);
            _overlayCameras.Clear();
            _boundBaseCamera = null;
        }

        private void TryAttach(UIScreen screen)
        {
            var cam = screen != null ? screen.Camera : null;
            if (cam == null)
            {
                return;
            }

            var camData = cam.GetUniversalAdditionalCameraData();
            if (camData == null || camData.renderType != CameraRenderType.Overlay)
            {
                return;
            }

            if (!_overlayCameras.Contains(cam))
            {
                _overlayCameras.Add(cam);
                SortOverlayCameras();
            }

            RebuildStack();
        }

        private void TryDetach(UIScreen screen)
        {
            var cam = screen != null ? screen.Camera : null;
            if (cam == null)
            {
                return;
            }

            if (_overlayCameras.Remove(cam))
            {
                RemoveFromCameraStack(_boundBaseCamera, cam);
            }
        }

        private void RebuildStack()
        {
            var baseCam = _boundBaseCamera != null
                ? _boundBaseCamera
                : (_baseCameraProvider != null ? _baseCameraProvider.GetBaseCamera() : Camera.main);
            if (baseCam == null)
            {
                return;
            }

            _boundBaseCamera = baseCam;
            var stack = baseCam.GetUniversalAdditionalCameraData()?.cameraStack;
            if (stack == null)
            {
                return;
            }

            for (var i = _overlayCameras.Count - 1; i >= 0; i--)
            {
                if (_overlayCameras[i] == null)
                {
                    _overlayCameras.RemoveAt(i);
                }
            }

            for (var i = 0; i < _overlayCameras.Count; i++)
            {
                stack.Remove(_overlayCameras[i]);
            }

            for (var i = 0; i < _overlayCameras.Count; i++)
            {
                stack.Add(_overlayCameras[i]);
            }
        }

        private void SortOverlayCameras()
        {
            _overlayCameras.Sort(static (a, b) =>
            {
                if (a == null)
                {
                    return b == null ? 0 : 1;
                }

                if (b == null)
                {
                    return -1;
                }

                return a.depth.CompareTo(b.depth);
            });
        }

        private static void RemoveFromCameraStack(Camera baseCam, Camera overlay)
        {
            if (baseCam == null || overlay == null)
            {
                return;
            }

            baseCam.GetUniversalAdditionalCameraData()?.cameraStack?.Remove(overlay);
        }

        private void DetachAll(Camera baseCam)
        {
            if (baseCam == null)
            {
                return;
            }

            var stack = baseCam.GetUniversalAdditionalCameraData()?.cameraStack;
            if (stack == null)
            {
                return;
            }

            for (var i = 0; i < _overlayCameras.Count; i++)
            {
                if (_overlayCameras[i] != null)
                {
                    stack.Remove(_overlayCameras[i]);
                }
            }
        }
    }
}
#endif
