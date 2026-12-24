using System.Linq;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// Gives an imported model materials the game renders correctly. The glTF importer's own shader ("glTF/Unlit", a shader graph)
/// left a dark, door-shaped hole in the model near doorways in the real game; with the engine's built-in "Standard" shader,
/// which most of the game's own world uses, the same model rendered fine (checked in game with the F8 probe). The texture is
/// carried over, and so is the gloss of a model that was made for "Standard" already; everything else keeps the Standard
/// defaults, which is what was tested.
/// </summary>
internal static class ModelMaterials
{
    private const string ShaderName = "Standard";
    private const string GlossProperty = "_Glossiness";

    public static void UseStandardShader(GameObject model)
    {
        Shader? shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            MonsterHost.Log.LogWarning($"Shader '{ShaderName}' is not available in this game build; the model keeps its own materials.");
            return;
        }

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m == null ? null! : Convert(m, shader)).ToArray();
        }
    }

    private static Material Convert(Material original, Shader shader)
    {
        var copy = new Material(shader) { name = original.name };
        Texture? texture = original.HasProperty("baseColorTexture") ? original.GetTexture("baseColorTexture") : original.mainTexture;
        if (texture != null)
        {
            copy.mainTexture = texture;
        }

        // The default is half glossy, which makes cloth look like foil.
        if (original.HasProperty(GlossProperty))
        {
            copy.SetFloat(GlossProperty, original.GetFloat(GlossProperty));
        }

        return copy;
    }
}
