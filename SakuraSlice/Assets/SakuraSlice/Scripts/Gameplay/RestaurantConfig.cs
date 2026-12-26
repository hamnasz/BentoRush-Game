using UnityEngine;

namespace SakuraSlice
{
    [CreateAssetMenu(fileName="RestaurantRules",menuName="Sakura Slice/Restaurant Rules")]
    public sealed class RestaurantConfig : ScriptableObject
    {
        public GameRules rules=new GameRules();
    }
}
