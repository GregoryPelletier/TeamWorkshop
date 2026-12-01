using UnityEngine;
using UnityEngine.SceneManagement;

public class NewGameLoader : MonoBehaviour
{
    public void LoadNewGame()
    {
        SceneManager.LoadScene("Level1_Woods_Skeleton");
    }
}