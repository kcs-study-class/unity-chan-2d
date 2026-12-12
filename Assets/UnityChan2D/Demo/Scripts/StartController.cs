using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

[RequireComponent(typeof(AudioSource))]
public class StartController : MonoBehaviour
{
    [SceneName]
    public string nextLevel;

    [SerializeField]
    private Key enter = Key.X;

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current[enter].wasPressedThisFrame)
        {
            StartCoroutine(LoadStage());
        }
    }

    private IEnumerator LoadStage()
    {
        foreach (AudioSource audioS in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            audioS.volume = 0.2f;
        }

        AudioSource audioSource = GetComponent<AudioSource>();
        audioSource.volume = 1;

        audioSource.Play();
        yield return new WaitForSeconds(audioSource.clip.length + 0.5f);
        UnityEngine.SceneManagement.SceneManager.LoadScene(nextLevel);
    }
}
