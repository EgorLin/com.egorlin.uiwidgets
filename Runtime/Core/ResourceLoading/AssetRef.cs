using System;
using System.Collections.Generic;
using UnityEngine;

namespace EgorLin.UIWidgets.Core
{
    [Serializable]
    public struct AssetRef<T> : IEquatable<AssetRef<T>> where T : UnityEngine.Object
    {
        [SerializeField] private T _directRef;
        [SerializeField] private string _addressableKey;

        public T DirectRef => _directRef;
        public string AddressableKey => _addressableKey;

        public bool IsDirect => _directRef != null;
        public bool IsAddressable => _directRef == null && !string.IsNullOrEmpty(_addressableKey);
        public bool IsEmpty => _directRef == null && string.IsNullOrEmpty(_addressableKey);

        public AssetRef(T directRef, string addressableKey = null)
        {
            _directRef = directRef;
            _addressableKey = addressableKey;
        }

        public static AssetRef<T> FromDirect(T asset) => new AssetRef<T>(asset, null);
        public static AssetRef<T> FromKey(string key) => new AssetRef<T>(null, key);

        public bool Equals(AssetRef<T> other)
        {
            return EqualityComparer<T>.Default.Equals(_directRef, other._directRef)
                   && string.Equals(_addressableKey, other._addressableKey, StringComparison.Ordinal);
        }

        public override bool Equals(object obj) => obj is AssetRef<T> other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = _directRef != null ? _directRef.GetHashCode() : 0;
                hash = (hash * 397) ^ (_addressableKey != null ? StringComparer.Ordinal.GetHashCode(_addressableKey) : 0);
                return hash;
            }
        }

        public static bool operator ==(AssetRef<T> left, AssetRef<T> right) => left.Equals(right);
        public static bool operator !=(AssetRef<T> left, AssetRef<T> right) => !left.Equals(right);
    }
}
