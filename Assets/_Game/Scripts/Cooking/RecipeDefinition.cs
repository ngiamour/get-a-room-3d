using UnityEngine;

[CreateAssetMenu(fileName = "NewRecipe", menuName = "Get A Room/Cooking/Recipe Definition")]
public class RecipeDefinition : ScriptableObject
{

    public enum PreparationMode
    {
        Automatic,
        HandsOn
    }
    
    [SerializeField] private ItemDefinition[] ingredients;
    [SerializeField] private ItemDefinition result;
    
    [SerializeField, Min(0f)] private float preparationTime = 2f;
    
    [SerializeField] private bool restartOnInterruptedHold = true;
    public bool RestartOnInterruptedHold => restartOnInterruptedHold;

    public ItemDefinition[] Ingredients => ingredients;
    public ItemDefinition Result => result;
    public float PreperationTime => preparationTime;

    [SerializeField] private PreparationMode preparationMode = PreparationMode.Automatic;
    [SerializeField, Min(0f)] private float overcookAfterSeconds = 0f;

    public PreparationMode Mode => preparationMode;
    public float OvercookAfterSeconds => overcookAfterSeconds;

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
