using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameSession : MonoBehaviour
{
    public static readonly string[] Scenes = {
        "MainMenu", "Level1_DormitoryRun", "Level2_LunchRush", "Level3_DinnerPeak", "EndlessRush"
    };
    public static GameSession Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        gameObject.AddComponent<Dispatch>();
    }

    public bool ChangeScene(int index, bool restart = false)
    {
        if (!restart && SceneManager.GetActiveScene().name == Scenes[index]) return false;
        SceneManager.LoadScene(Scenes[index]);
        return true;
    }
}
