using System.Collections.Generic;

namespace EgorLin.UIWidgets.Core
{
    public interface IInteractableGuard
    {
        bool IsLocked { get; }
        bool CanInteract(UIWidget widget);
        void LockAll();
        void UnlockAll();
        void Allow(UIWidget widget);
        void Disallow(UIWidget widget);
        void AllowOnly(UIWidget widget);
        void ClearAllowed();
    }

    public sealed class InteractableGuard : IInteractableGuard
    {
        private readonly HashSet<UIWidget> _allowed = new HashSet<UIWidget>();

        public bool IsLocked { get; private set; }

        public bool CanInteract(UIWidget widget)
        {
            if (!IsLocked)
            {
                return true;
            }

            return widget != null && _allowed.Contains(widget);
        }

        public void LockAll()
        {
            IsLocked = true;
        }

        public void UnlockAll()
        {
            IsLocked = false;
            _allowed.Clear();
        }

        public void Allow(UIWidget widget)
        {
            if (widget != null)
            {
                _allowed.Add(widget);
            }
        }

        public void Disallow(UIWidget widget)
        {
            if (widget != null)
            {
                _allowed.Remove(widget);
            }
        }

        public void AllowOnly(UIWidget widget)
        {
            _allowed.Clear();
            IsLocked = true;
            if (widget != null)
            {
                _allowed.Add(widget);
            }
        }

        public void ClearAllowed()
        {
            _allowed.Clear();
        }
    }
}
