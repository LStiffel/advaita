using UnityEngine;

// Zone de combat (trigger couvrant la salle) : engage ses ennemis quand le joueur entre,
// les désengage quand il en ressort. Les ennemis doivent avoir canChase = true pour attendre la zone.
[RequireComponent(typeof(Collider2D))]
public class CombatArea : MonoBehaviour
{
    public TutorialEnemy[] enemies;

    // Le joueur peut avoir plusieurs colliders : on ne désengage qu'une fois le dernier sorti
    private int playerCollidersInside = 0;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerCollidersInside++;
        if (playerCollidersInside == 1) SetEngaged(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerCollidersInside = Mathf.Max(0, playerCollidersInside - 1);
        if (playerCollidersInside == 0) SetEngaged(false);
    }

    private void SetEngaged(bool engaged)
    {
        foreach (TutorialEnemy enemy in enemies)
            if (enemy != null) enemy.SetEngaged(engaged);
    }
}
