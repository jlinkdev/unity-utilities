using UnityEngine;

namespace JLink.Eyes
{
    [CreateAssetMenu(menuName = "JLink/Procedural Eyes/Eye Design", fileName = "Eye Design")]
    public sealed class EyeDesign : ScriptableObject
    {
        public EyeSettings settings = new EyeSettings();
        internal int Revision { get; private set; }

        private void OnValidate() => Revision++;
    }
}
