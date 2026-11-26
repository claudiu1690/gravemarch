using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 21 (Core C): the owned Synty props and placeholder materials the places on the field use, gathered by the
    /// editor step GMR21C.Prepare into Assets/Gravemarch/Core/Resources/GMFieldPlaces.asset (nothing looked up by path).
    public class FieldPlacesLib : ScriptableObject
    {
        public GameObject[] urns = new GameObject[0];        // PolygonDarkFortress SM_Prop_Urn_01..06
        public GameObject[] urnsBroken = new GameObject[0];  // PolygonDarkFortress SM_Prop_Urn_Damaged_01, _02, SM_Prop_Urn_01_Damaged_01
        public GameObject reliquary;                         // PolygonDarkFortress SM_Prop_Chest_01
        public GameObject brazier;                           // PolygonDarkFortress SM_Prop_Brazier_01 (beside the Reliquary)
        public GameObject altar;                             // PolygonDarkFortress SM_Prop_Altar_01
        public Material ring;                                // alpha-blended particle material (vertex colour): the dark shrine spots, the altar ring
        public Material mapMark;                             // the same, for the autotest's overview picture

        static FieldPlacesLib _i; static bool tried;
        public static FieldPlacesLib I { get { if (!_i && !tried) { tried = true; _i = Resources.Load<FieldPlacesLib>("GMFieldPlaces"); } return _i; } }
    }
}
