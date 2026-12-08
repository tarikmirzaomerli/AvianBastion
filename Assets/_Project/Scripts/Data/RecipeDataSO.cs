using UnityEngine;

namespace AvianBastion.Data
{
    [CreateAssetMenu(fileName = "RecipeData", menuName = "AvianBastion/Data/Recipe Data")]
    public class RecipeDataSO : ScriptableObject
    {
        [Header("Ingredients (Order Independent: A + B == B + A)")]
        [SerializeField] private BirdDataSO birdA;
        [SerializeField] private BirdDataSO birdB;

        [Header("Result")]
        [SerializeField] private BirdDataSO resultBird;

        public BirdDataSO BirdA => birdA;
        public BirdDataSO BirdB => birdB;
        public BirdDataSO ResultBird => resultBird;

        /// <summary>
        /// Returns true if the pair (first, second) matches (birdA, birdB) in either order.
        /// </summary>
        public bool Matches(BirdDataSO first, BirdDataSO second)
        {
            if (birdA == null || birdB == null || first == null || second == null)
            {
                return false;
            }

            bool directMatch = IsSameBird(birdA, first) && IsSameBird(birdB, second);
            bool reverseMatch = IsSameBird(birdA, second) && IsSameBird(birdB, first);
            return directMatch || reverseMatch;
        }

        public void Configure(BirdDataSO first, BirdDataSO second, BirdDataSO result)
        {
            birdA = first;
            birdB = second;
            resultBird = result;
        }

        private static bool IsSameBird(BirdDataSO left, BirdDataSO right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left == null || right == null)
            {
                return false;
            }

            return string.Equals(left.BirdId, right.BirdId, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
