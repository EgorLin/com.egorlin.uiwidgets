#if UIWIDGETS_PRIMETWEEN
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using PrimeTween;
using UnityEngine;

namespace EgorLin.UIWidgets.PrimeTween
{
    [Serializable]
    public sealed class PrimeTweenTransitionModule : WidgetModule, IWidgetTransition
    {
        [SerializeField] private Transform _target;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private bool _animateScale = true;
        [SerializeField] private Vector3 _hiddenScale = new Vector3(0.9f, 0.9f, 1f);
        [SerializeField] private Vector3 _shownScale = Vector3.one;
        [SerializeField] private bool _animateAlpha = true;
        [SerializeField] private float _showDuration = 0.25f;
        [SerializeField] private Ease _showEase = Ease.OutBack;
        [SerializeField] private float _hideDuration = 0.18f;
        [SerializeField] private Ease _hideEase = Ease.InBack;
        [SerializeField] private bool _useUnscaledTime = true;

        private Sequence _activeSequence;

        private Transform Target => _target != null ? _target : (Owner != null ? Owner.RectTransform : null);

        public async UniTask PlayShowAsync(CancellationToken ct)
        {
            StopActive();

            var target = Target;
            if (target == null)
            {
                return;
            }

            if (_animateScale)
            {
                target.localScale = _hiddenScale;
            }

            if (_animateAlpha && _canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }

            _activeSequence = Sequence.Create(useUnscaledTime: _useUnscaledTime);
            if (_animateScale)
            {
                _ = _activeSequence.Group(Tween.Scale(target, _shownScale, _showDuration, _showEase, useUnscaledTime: _useUnscaledTime));
            }

            if (_animateAlpha && _canvasGroup != null)
            {
                _ = _activeSequence.Group(Tween.Alpha(_canvasGroup, 1f, _showDuration, Ease.OutQuad, useUnscaledTime: _useUnscaledTime));
            }

            using (ct.Register(static state => ((PrimeTweenTransitionModule)state).StopActive(), this))
            {
                await _activeSequence.ToUniTask().AttachExternalCancellation(ct);
            }
        }

        public async UniTask PlayHideAsync(CancellationToken ct)
        {
            StopActive();

            var target = Target;
            if (target == null)
            {
                return;
            }

            _activeSequence = Sequence.Create(useUnscaledTime: _useUnscaledTime);
            if (_animateScale)
            {
                _ = _activeSequence.Group(Tween.Scale(target, _hiddenScale, _hideDuration, _hideEase, useUnscaledTime: _useUnscaledTime));
            }

            if (_animateAlpha && _canvasGroup != null)
            {
                _ = _activeSequence.Group(Tween.Alpha(_canvasGroup, 0f, _hideDuration, Ease.InQuad, useUnscaledTime: _useUnscaledTime));
            }

            using (ct.Register(static state => ((PrimeTweenTransitionModule)state).StopActive(), this))
            {
                await _activeSequence.ToUniTask().AttachExternalCancellation(ct);
            }
        }

        public void SetShownImmediate()
        {
            StopActive();
            var target = Target;
            if (target != null && _animateScale)
            {
                target.localScale = _shownScale;
            }

            if (_animateAlpha && _canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
            }
        }

        public void SetHiddenImmediate()
        {
            StopActive();
            var target = Target;
            if (target != null && _animateScale)
            {
                target.localScale = _hiddenScale;
            }

            if (_animateAlpha && _canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
            }
        }

        public override void OnPoolReturn()
        {
            StopActive();
        }

        public override void OnDeInit()
        {
            StopActive();
        }

        private void StopActive()
        {
            if (_activeSequence.isAlive)
            {
                _activeSequence.Stop();
            }
        }
    }
}
#endif
