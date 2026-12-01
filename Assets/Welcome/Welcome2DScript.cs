using UnityEngine;

namespace Unity.U2D.Welcome
{
    [CreateAssetMenu(fileName = "Welcome2DScript", menuName = "Welcome/Welcome2DScript")]
    class Welcome2DScript : ScriptableObject
    {
        /// <summary>Opens Unity’s 2D resources page from the template welcome screen.</summary>
        public static void Open2DLandingPage()
        {
            Application.OpenURL("https://unity.com/features/2d");
        }
    }
}
