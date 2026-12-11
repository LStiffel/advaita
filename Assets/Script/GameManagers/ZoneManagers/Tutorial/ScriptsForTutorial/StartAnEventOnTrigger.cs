using UnityEngine;

public class StartAnEventOnTrigger : MonoBehaviour
{
    public string eventName;

    public void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            FindFirstObjectByType<TutorialManager>().DoAction(eventName);
        }
    }
}
