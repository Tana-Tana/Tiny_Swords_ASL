using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SignQuest.Game
{
    /// <summary>The list of sign assets the game uses; written by Tools/SignQuest/Sync Sign Catalog.</summary>
    [CreateAssetMenu(menuName = "SignQuest/Sign Catalog", fileName = "SignCatalog")]
    public sealed class SignCatalogAsset : ScriptableObject
    {
        public const string AssetPath = "Assets/_GAME/Game/Content/SignCatalog.asset";

        public List<SignDefinition> Signs = new List<SignDefinition>();

        public SignCatalog Build() => new SignCatalog(Signs.Where(s => s != null).Select(s => s.ToData()));
    }
}
