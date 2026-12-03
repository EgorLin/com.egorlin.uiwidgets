using System;
using EgorLin.UIWidgets.Core;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    [Serializable]
    public sealed class ButtonSoundModule : ButtonModule
    {
        [SerializeField] private int _soundId;
        [SerializeField] private string _soundKey;

        private IUISoundPlayer _soundPlayer;

        protected override void OnBind()
        {
            Services.TryResolve(out _soundPlayer);
        }

        public override void OnClick()
        {
            if (_soundPlayer == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(_soundKey))
            {
                _soundPlayer.Play(_soundKey);
            }
            else if (_soundId != 0)
            {
                _soundPlayer.Play(_soundId);
            }
        }
    }
}
