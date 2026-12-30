using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CustomerAnimationDriver))]
public class CustomerAppearanceSelector : MonoBehaviour
{
    [Serializable]
    private class Appearance
    {
        public GameObject prefab;

        [Min(0.01f)]
        public float scaleMultiplier = 1f;

        public float referenceWalkSpeed = 2f;
        public float referenceSeatHeight = 0.5f;
        public float standingVerticalOffset = -0.05f;
    }

    [Header("References")]
    [SerializeField] private Transform visualRoot;

    [SerializeField]
    private RuntimeAnimatorController sharedController;

    [Header("Available Appearances")]
    [SerializeField] private Appearance[] appearances;

    private void Awake()
    {
        if (visualRoot == null ||
            sharedController == null ||
            appearances == null)
        {
            Debug.LogError("Missing appearance references.", this);
            return;
        }

        List<Appearance> available = new List<Appearance>();

        foreach (Appearance appearance in appearances)
        {
            if (appearance != null && appearance.prefab != null)
                available.Add(appearance);
        }

        if (available.Count == 0)
        {
            Debug.LogError("No customer appearances assigned.", this);
            return;
        }

        Appearance selected = available[
            UnityEngine.Random.Range(0, available.Count)
        ];

        GameObject instance = Instantiate(
            selected.prefab,
            visualRoot,
            false
        );

        instance.transform.localScale *= selected.scaleMultiplier;

        Animator bodyAnimator = null;

        foreach (Animator candidate in
                 instance.GetComponentsInChildren<Animator>(true))
        {
            if (candidate.avatar != null &&
                candidate.avatar.isValid &&
                candidate.avatar.isHuman)
            {
                bodyAnimator = candidate;
                break;
            }
        }

        if (bodyAnimator == null)
        {
            Debug.LogError(
                "Valid Humanoid Animator missing: " + selected.prefab.name,
                this
            );

            Destroy(instance);
            return;
        }

        bodyAnimator.runtimeAnimatorController = sharedController;

        GetComponent<CustomerAnimationDriver>().ConfigureVisual(
            visualRoot,
            bodyAnimator,
            selected.referenceWalkSpeed,
            selected.referenceSeatHeight,
            selected.standingVerticalOffset
        );
    }
}