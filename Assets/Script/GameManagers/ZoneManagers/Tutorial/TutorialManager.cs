using UnityEngine;

public class TutorialManager : ZoneManager
{
    public GameObject player;
    public Transform skipTutorialSpawnPoint;
    public PromptManager promptManager;

    private const string SkipTutorialRewardFlag = "tutorial:skipReward";

    void Start()
    {
    }
    public override void DoAction(string actionName)
    {
        // Plusieurs actions séparées par ';' (ex. "openBossDoor;endDemo")
        if (actionName.Contains(";"))
        {
            foreach (string action in actionName.Split(';'))
                DoAction(action.Trim());
            return;
        }

        switch (actionName)
        {
            case "skipTutorial":
                SkipTutorial();
                break;
            case "openBossDoor":
                OpenBossDoor();
                break;
            case "endDemo":
                DemoEndScreen.Show();
                break;
        }
    }
    public void SkipTutorial()
    {
        player.transform.position = skipTutorialSpawnPoint.transform.position;

        // L'équipement n'est donné qu'une fois : l'inventaire est gardé à la mort
        if (GameProgress.HasFlag(SkipTutorialRewardFlag)) return;
        GameProgress.SetFlag(SkipTutorialRewardFlag);

        ItemData sword = Resources.Load<ItemData>("Items/Weapons/BasicSword");
        if (sword != null) player.GetComponent<PlayerInventory>().ReceiveItem(sword);
        ItemData shield = Resources.Load<ItemData>("Items/Shields/BasicShield");
        if (shield != null) player.GetComponent<PlayerInventory>().ReceiveItem(shield);
        ItemData spear = Resources.Load<ItemData>("Items/Weapons/BasicSpear");
        if (spear != null) player.GetComponent<PlayerInventory>().ReceiveItem(spear);
    }

    public void OpenBossDoor()
    {
        FindFirstObjectByType<DoorManager>().OpenDoor(1);
    }
}
