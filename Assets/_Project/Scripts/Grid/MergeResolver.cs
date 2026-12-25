using System.Collections.Generic;
using AvianBastion.Combat;
using AvianBastion.Core;
using AvianBastion.Data;
using UnityEngine;

namespace AvianBastion.Grid
{
    /// <summary>
    /// Resolves drag-and-drop outcomes: Move, Swap, Level Up (same species + same level),
    /// and Hybrid Mix (two different base birds matching a RecipeDataSO).
    /// </summary>
    public class MergeResolver : MonoBehaviour
    {
        [Header("Recipe Registry")]
        [SerializeField] private List<RecipeDataSO> recipes = new List<RecipeDataSO>();

        [Header("Merge Rules")]
        [Min(2)]
        [SerializeField] private int maxBirdLevel = 5;

        public IReadOnlyList<RecipeDataSO> Recipes => recipes;
        public int MaxBirdLevel => maxBirdLevel;

        public void ConfigureRecipes(List<RecipeDataSO> recipeList)
        {
            recipes = recipeList != null ? new List<RecipeDataSO>(recipeList) : new List<RecipeDataSO>();
        }

        /// <summary>
        /// Evaluates what will happen if draggedBird is dropped onto targetSlot without mutating state.
        /// </summary>
        public MergeType EvaluateInteraction(BirdUnit draggedBird, NestSlot targetSlot, out BirdDataSO hybridResult)
        {
            hybridResult = null;

            if (draggedBird == null || draggedBird.Data == null || targetSlot == null || !targetSlot.IsUnlocked)
            {
                return MergeType.None;
            }

            if (draggedBird.CurrentSlot == targetSlot)
            {
                return MergeType.None;
            }

            if (targetSlot.IsEmpty)
            {
                return MergeType.Move;
            }

            BirdUnit targetBird = targetSlot.CurrentBird;
            if (targetBird == null || targetBird.Data == null)
            {
                return MergeType.Move;
            }

            // 1. Same species & same level -> Level Up
            bool sameSpecies = AreSameSpecies(draggedBird.Data, targetBird.Data);
            if (sameSpecies && draggedBird.Level == targetBird.Level && targetBird.Level < maxBirdLevel)
            {
                return MergeType.LevelUp;
            }

            // 2. Two different base birds -> Check RecipeDataSO for Hybrid Mix
            if (!sameSpecies && draggedBird.Data.IsBaseBird && targetBird.Data.IsBaseBird)
            {
                RecipeDataSO matchingRecipe = FindRecipe(draggedBird.Data, targetBird.Data);
                if (matchingRecipe != null && matchingRecipe.ResultBird != null)
                {
                    hybridResult = matchingRecipe.ResultBird;
                    return MergeType.HybridMix;
                }
            }

            // 3. Occupied by incompatible bird -> Swap
            return MergeType.Swap;
        }

        /// <summary>
        /// Executes the evaluated merge/move/swap interaction and fires appropriate GameEvents.
        /// </summary>
        public MergeType ResolveDrop(BirdUnit draggedBird, NestSlot targetSlot)
        {
            MergeType outcome = EvaluateInteraction(draggedBird, targetSlot, out BirdDataSO hybridResult);
            if (outcome == MergeType.None)
            {
                return MergeType.None;
            }

            NestSlot originSlot = draggedBird.CurrentSlot;
            BirdUnit targetBird = targetSlot.CurrentBird;

            switch (outcome)
            {
                case MergeType.Move:
                    if (originSlot != null)
                    {
                        originSlot.ClearBird();
                    }

                    targetSlot.AssignBird(draggedBird, snapToSlot: true);
                    break;

                case MergeType.Swap:
                    if (originSlot != null)
                    {
                        originSlot.ClearBird();
                    }

                    targetSlot.ClearBird();
                    targetSlot.AssignBird(draggedBird, snapToSlot: true);

                    if (originSlot != null && targetBird != null)
                    {
                        originSlot.AssignBird(targetBird, snapToSlot: true);
                    }
                    break;

                case MergeType.LevelUp:
                    if (originSlot != null)
                    {
                        originSlot.ClearBird();
                    }

                    int nextLevel = targetBird.Level + 1;
                    Destroy(draggedBird.gameObject);

                    targetBird.UpgradeTo(targetBird.Data, nextLevel);
                    HapticManager.Light();
                    GameEvents.RaiseBirdMerged(targetBird, targetSlot, MergeType.LevelUp);
                    break;

                case MergeType.HybridMix:
                    if (originSlot != null)
                    {
                        originSlot.ClearBird();
                    }

                    int hybridLevel = Mathf.Max(1, Mathf.Min(draggedBird.Level, targetBird.Level));
                    Destroy(draggedBird.gameObject);

                    targetBird.UpgradeTo(hybridResult, hybridLevel);
                    HapticManager.Medium();
                    GameEvents.RaiseBirdMerged(targetBird, targetSlot, MergeType.HybridMix);
                    bool firstDiscovery = SpeciesDiscoveryBook.TryRegisterDiscovery(hybridResult);
                    if (firstDiscovery)
                    {
                        FloatingCombatText.SpawnDiscovery(
                            targetSlot.transform.position + Vector3.up * 0.45f,
                            $"{Loc.T("YENİ HİBRİT", "NEW HYBRID")}: {Loc.Upper(Loc.GetBirdName(hybridResult))}!");
                    }
                    break;
            }

            return outcome;
        }

        public RecipeDataSO FindRecipeByIds(string firstBirdId, string secondBirdId)
        {
            if (recipes == null || string.IsNullOrWhiteSpace(firstBirdId) || string.IsNullOrWhiteSpace(secondBirdId))
            {
                return null;
            }

            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDataSO r = recipes[i];
                if (r == null || r.BirdA == null || r.BirdB == null || r.ResultBird == null) continue;

                bool direct = string.Equals(r.BirdA.BirdId, firstBirdId, System.StringComparison.OrdinalIgnoreCase)
                    && string.Equals(r.BirdB.BirdId, secondBirdId, System.StringComparison.OrdinalIgnoreCase);
                bool reverse = string.Equals(r.BirdA.BirdId, secondBirdId, System.StringComparison.OrdinalIgnoreCase)
                    && string.Equals(r.BirdB.BirdId, firstBirdId, System.StringComparison.OrdinalIgnoreCase);

                if (direct || reverse)
                {
                    return r;
                }
            }

            return null;
        }

        public RecipeDataSO FindRecipe(BirdDataSO first, BirdDataSO second)
        {
            if (recipes == null || first == null || second == null)
            {
                return null;
            }

            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDataSO recipe = recipes[i];
                if (recipe != null && recipe.Matches(first, second))
                {
                    return recipe;
                }
            }

            return null;
        }

        private static bool AreSameSpecies(BirdDataSO a, BirdDataSO b)
        {
            if (ReferenceEquals(a, b))
            {
                return true;
            }

            if (a == null || b == null)
            {
                return false;
            }

            return string.Equals(a.BirdId, b.BirdId, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
