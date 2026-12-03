using System;
using EgorLin.UIWidgets.Core;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    [Serializable]
    public sealed class ScreenSoundModule : ScreenModule
    {
        [SerializeField] private int _showSoundId;
        [SerializeField] private string _showSoundKey;
        [SerializeField] private int _hideSoundId;
        [SerializeField] private string _hideSoundKey;

        private IUISoundPlayer _soundPlayer;

        protected override void OnBind()
        {
            Services.TryResolve(out _soundPlayer);
        }

        public override void OnShowBegin()
        {
            PlaySound(_showSoundId, _showSoundKey);
        }

        public override void OnHideBegin()
        {
            PlaySound(_hideSoundId, _hideSoundKey);
        }

        private void PlaySound(int soundId, string soundKey)
        {
            if (_soundPlayer == null)
            {
                return;
            }

            if (!string.IsNullOrEmpty(soundKey))
            {
                _soundPlayer.Play(soundKey);
            }
            else if (soundId != 0)
            {
                _soundPlayer.Play(soundId);
            }
        }
    }
}
