using System;
using System.Security.Cryptography;
using System.Text;
using UnityEngine.AddressableAssets;

namespace MeldDev.AddressablesCore.Tests.Editor.TestDoubles
{
    public static class TestAssetReferences
    {
        public static AssetReference WithLabel(string label)
        {
            return new AssetReference(LabelToGuid(label));
        }

        public static AssetReferenceGameObject GameObjectWithLabel(string label)
        {
            return new AssetReferenceGameObject(LabelToGuid(label));
        }

        private static string LabelToGuid(string label)
        {
            using var md5 = MD5.Create();
            var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(label ?? string.Empty));
            return new Guid(hash).ToString("N");
        }
    }
}
