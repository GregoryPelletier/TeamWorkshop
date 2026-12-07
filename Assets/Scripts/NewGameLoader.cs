using UnityEngine;
using UnityEngine.SceneManagement;

public class NewGameLoader : MonoBehaviour
{
    public void LoadNewGame()
    {
        LoadingScreen.LoadScene("Level1_Woods_Skeleton");
    }
}