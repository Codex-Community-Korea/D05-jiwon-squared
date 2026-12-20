using TMPro;
using UnityEngine;

public sealed class EgoStoryArt : ScriptableObject
{
    public Texture2D ego, resistance, metal, restoredCity;
    public TMP_FontAsset korean;
    [Tooltip("Optional portraits in city order: Memory, Probability, Curse, Connection.")]
    public Texture2D[] villains=new Texture2D[4];
    [Tooltip("City backdrops in order: Memory blue, Probability purple, Curse red, Connection green.")]
    public Texture2D[] cityBackgrounds=new Texture2D[4];
    [Tooltip("Ruins atlas: Memory top-left, Probability top-right, Curse bottom-left, Connection bottom-right.")]
    public Texture2D ruinedCityAtlas;
}