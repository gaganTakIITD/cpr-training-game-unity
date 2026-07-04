using UnityEngine;

namespace CPRGame
{
    /// <summary>
    /// Unity 6000.5 object lookup.
    /// </summary>
    public static class CPRObjectFinder
    {
        public static T FindFirst<T>() where T : Object
        {
            return Object.FindAnyObjectByType<T>(FindObjectsInactive.Exclude);
        }
    }
}
