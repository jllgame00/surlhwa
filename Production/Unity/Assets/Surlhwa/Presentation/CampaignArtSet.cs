using UnityEngine;

namespace Surlhwa.Presentation
{
    // Presentation references only. Never contains recipes, quantities or progression.
    [CreateAssetMenu(menuName="Surlhwa/ACT 1 presentation art")]
    public sealed class CampaignArtSet : ScriptableObject
    {
        public Texture2D Bottle, Jigger, Mixing, Rocks, Cocktail, Spoon, FloatSpoon, Strainer, Ice, Grip;
        public Texture2D TallGlass, Flute, OrangeSlice, OrangeZest, ShakerSheet;
        public bool RefineMemorySurfaces;
        public bool RefineToolMotion;
        public Material[] BartenderIdle;
        public Material[] OrdinaryCoat;
        public Material[] OrdinaryBun;
        public Sprite Linen, Facing, Leaf, Plate, BookMark, Hem;
        public Sprite Key, Call, Row, Picked, Over, Down, Off, Brackets;
        public Sprite BlankPage, HeardPage, KeptPage;
        public Texture2D[] SupplyBottles;
        public Texture2D Cherry, ShakerLid, Tongs;
        public Shader LiquidShader;
    }
}
