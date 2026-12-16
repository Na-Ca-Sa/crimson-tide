using UnityEngine;

public interface IInteractable
{
    void Interact();
}

public class Interactor : MonoBehaviour
{
    public float interactRange = 3f;

    public GameObject interactUI;

    private IInteractable currentInteractable;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        interactUI.SetActive(false);

    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void DetechInteractable()
    {
        Ray ray = new Ray();
    }
}
