#if UIWIDGETS_PRIMETWEEN
using System;
using EgorLin.UIWidgets.Components;
using PrimeTween;
using UnityEngine;

namespace EgorLin.UIWidgets.PrimeTween
{
    [Serializable]
    public sealed class PrimeTweenButtonPressModule : ButtonModule
    {
        [SerializeField] private Transform _target;
        [SerializeField] private float _pressedScale = 0.92f;
        [SerializeField] private float _pressDuration = 0.08f;
        [SerializeField] private float _releaseDuration = 0.12f;
        [SerializeField] private Ease _pressEase = Ease.OutQuad;
        [SerializeField] private Ease _releaseEase = Ease.OutBack;
        [SerializeField] private bool _useUnscaledTime = true;

        private Tween _activeTween;

        private Transform Target => _target != null ? _target : (Owner != null ? Owner.RectTransform : null);

        public override void OnPointerDown()
        {
            var target = Target;
            if (target == null)
            {
                return;
            }

            StopActive();
            _activeTween = Tween.Scale(target, _pressedScale, _pressDuration, _pressEase, useUnscaledTime: _useUnscaledTime);
        }

        public override void OnPointerUp()
        {
            var target = Target;
            if (target == null)
            {
                return;
            }

            StopActive();
            _activeTween = Tween.Scale(target, 1f, _releaseDuration, _releaseEase, useUnscaledTime: _useUnscaledTime);
        }

        public override void OnHideBegin() => StopActive();
        public override void OnPoolReturn() => StopActive();
        public override void OnDeInit() => StopActive();

        private void StopActive()
        {
            if (_activeTween.isAlive)
            {
                _activeTween.Stop();
            }
        }
    }
}
#endif
