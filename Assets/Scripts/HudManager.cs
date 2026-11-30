using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HudManager : MonoBehaviour
{
    public static HudManager Instance;

    [Header("GameObjects")]
    [SerializeField] private Transform aim;
    [SerializeField] private Transform Slider;
    [SerializeField] private Transform PipeMania;
    [SerializeField] private Transform FlowFree;
    [SerializeField] private Transform CirclePuzzle;

    [Header("Puzzles UI")]
    [SerializeField] private CircleBoard circlePuzzle;
    [SerializeField] private FlowBoard flowFreePuzzle;
    [SerializeField] private ManiaBoard pipeManiaPuzzle;
    
    
    [Header("FadeController")]
    [SerializeField] private FadeController fadeController;

    private bool isWin = false;
    private bool isLose = false; 

    public CircleBoard circleBoard => circlePuzzle;
    public FlowBoard flowBoard => flowFreePuzzle;
    public ManiaBoard pipeManiaBoard => pipeManiaPuzzle;
    public FadeController _FadeController => fadeController;
    
    private PuzzleManager puzzleManager;
    
    
    private bool isTarget = false;
    
    public bool IsTarget => isTarget;
    
    void Awake()
    {
        if (Instance == null)
            Instance = this;
    }

    public void SetPuzzleManager(PuzzleManager manager)
    {
        puzzleManager = manager;
    }
    
    public void OpenPuzzle(PuzzleType getType)
    {
        if(isTarget) return;
        
        isTarget = true;
        
        GameManager.instance.RailPlayerMovement.SetCanMove(false);
        
        switch (getType)
        {
            case PuzzleType.Slider: Slider.gameObject.SetActive(true); break;
            case PuzzleType.PipeMania: PipeMania.gameObject.SetActive(true); break;
            case PuzzleType.FlowFree: FlowFree.gameObject.SetActive(true); break;
            case PuzzleType.CirclePuzzle: CirclePuzzle.gameObject.SetActive(true); break;
        }
    }

    public void CheckWin()
    {
        puzzleManager.CheckWin();
    }
    private bool isClosing;

    public void ClosePuzzle()
    {
        if (isClosing) return;
        isClosing = true;          // isTarget sigue en true durante el cierre
        StartCoroutine(Wait());
    }

    private IEnumerator Wait()
    {
        yield return new WaitForSeconds(1f);

        Slider.gameObject.SetActive(false);
        PipeMania.gameObject.SetActive(false);
        FlowFree.gameObject.SetActive(false);
        CirclePuzzle.gameObject.SetActive(false);

        fadeController.FadeIn();

        yield return new WaitForSeconds(0.3f);

        if (GameManager.instance.ActiveNpc != null)
            GameManager.instance.ActiveNpc.NextDialogue();

        isTarget = false;
        isClosing = false;

        GameManager.instance.ChangeWorldState(true);
    }
}
