using UnityEngine;

namespace Dustline.Raid
{
    // Holds the meshes the suburbs builder makes (ground bands, merged chunks, houses, forest) as sub-assets in one
    // binary file. The project stores assets as text, which doubles the size of mesh data and once pushed a single
    // generated file over GitHub's 100 MB limit.
    [PreferBinarySerialization]
    public class SuburbsMeshStore : ScriptableObject
    {
    }
}
