using UnityEngine;

public class BuildAreaHover : MonoBehaviour
{
    [SerializeField] private BuilderController builder;
    [SerializeField] private Animator zoneAnimator;

    public void OnPointerEnter()
    {
        Debug.Log("ENTER");

        if (zoneAnimator != null)
        {
            zoneAnimator.SetBool("Hovering", true);

            Debug.Log("Animator Hovering = " +
                    zoneAnimator.GetBool("Hovering"));
        }
    }

    public void OnPointerExit()
    {
        Debug.Log("EXIT");

        if (zoneAnimator != null)
            zoneAnimator.SetBool("Hovering", false);
    }

    public void BuilderMouseIsHovering()
    {
        builder.SetHoveringBuildArea(true);
    }

        public void BuilderMouseNotHovering()
    {
        builder.SetHoveringBuildArea(false);
    }
}