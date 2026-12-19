using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Get A Room/Cooking/Recipe Definition")]
public class RecipeDefinition : ScriptableObject
{
    [SerializeField] private ItemDefinition[] ingredients;
    [SerializeField] private ItemDefinition result;
    
    [SerializeField, Min(0f)] private float preparationTime = 2f;

    public ItemDefinition[] Ingredients => ingredients;
    public ItemDefinition Result => result;
    public float PreperationTime => preparationTime;

    public bool IsValid
    {
        get
        {
            if (result == null || result.WorldPrefab == null)
                return false;

            if (ingredients == null || ingredients.Length == 0)
                return false;
            foreach (ItemDefinition ingredient in ingredients)
            {
                if (ingredient == null)
                    return false;
            }

            return true;
        }
    }
}
