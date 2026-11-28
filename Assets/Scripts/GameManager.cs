using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class GameManager : MonoBehaviour
{
    
    public static GameManager instance;
    
    [SerializeField] private ShaderPosition shaderWorldPosition;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private HudManager hudManager;
    [SerializeField] private RailPlayerMovement playerMovement;
    [SerializeField] private EnergyOrbController energyOrbController; 
    [SerializeField] private CameraMovement2 cameraMovement2;
    [SerializeField] private VideoPlayer victoryVideoPlayer;
    [SerializeField] private GameObject victoryVideoOverlay;
    
    [Header("Victory")]
    [SerializeField] private bool Victory;
    [SerializeField, Min(0f)] private float postShaderCameraHoldDuration = 3f;
    [Tooltip("Maximum time the camera stays at the wide shot after the world transition starts.")]
    [SerializeField, Min(0f)] private float maxShaderWideShotDuration = 20f;

    private NPCDialogue activeNpc;
    
    
    private bool isTalking = false;
    private bool ShaderSize = false;
    private bool hasOrb = false;
    private bool isVictorySequenceRunning;
    private bool isWaitingToReturnCamera;
    private bool isReturningFromVictoryCamera;
    private bool shaderChangeCompleted;
    
    
    public DialogueManager DialogueManager => dialogueManager;
    public HudManager HudManager => hudManager;
    public RailPlayerMovement RailPlayerMovement => playerMovement;
    public bool IsTalking => isTalking;
    public NPCDialogue ActiveNpc => activeNpc;
    public bool HasOrb => hasOrb;
    public bool IsOrbFull => energyOrbController.IsFull;
    public bool UsesCameraMovement2 => cameraMovement2 != null;
    
    private void Start()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);

        if (victoryVideoPlayer != null) victoryVideoPlayer.playOnAwake = false;
        if (victoryVideoOverlay != null) victoryVideoOverlay.SetActive(false);

        if (Victory) StartCoroutine(BuildVictory());
    }

    private void Update()
    {
        if (!ShaderSize) return;

        ShaderSize = false;
        if (shaderWorldPosition == null)
        {
            Debug.LogError("Assign a ShaderPosition reference before changing the world state.", this);
            ChangeWorldState(false);
            return;
        }

        shaderWorldPosition.ChangeSize();
    }
    
    public void ChangeTalking(bool talking)
    {
        isTalking = talking;
    }

    public void SetNpc(NPCDialogue npcDialogue)
    {
        activeNpc = npcDialogue;
    }

    public void ChangeWorldState(bool state)
    {
        if (!state)
        {
            ShaderSize = false;
            if (isVictorySequenceRunning && (isWaitingToReturnCamera || isReturningFromVictoryCamera))
            {
                shaderChangeCompleted = true;
                return;
            }

            if (isVictorySequenceRunning)
            {
                if (cameraMovement2 != null && cameraMovement2.IsAtVictoryWideShot)
                {
                    shaderChangeCompleted = true;
                    isWaitingToReturnCamera = true;
                    isReturningFromVictoryCamera = false;
                    float returnStartDeadline = Time.time + maxShaderWideShotDuration;
                    StartCoroutine(ReturnCameraAfterShader(returnStartDeadline));
                }
                else
                {
                    CompleteVictorySequence();
                }
            }
            return;
        }

        if (isVictorySequenceRunning) return;

        if (cameraMovement2 != null)
        {
            isVictorySequenceRunning = true;
            if (!cameraMovement2.PlayVictoryCameraAnimation(ContinueVictorySequence))
                ChangeWorldState(false);
            return;
        }

        ShaderSize = true;
        CameraMovement legacyCameraMovement = GetComponent<CameraMovement>();
        if (legacyCameraMovement != null)
        {
            legacyCameraMovement.PlayCameraAnimation();
            return;
        }

        Debug.LogError("Assign a CameraMovement2 reference to play the victory camera animation.", this);
    }

    private void ContinueVictorySequence()
    {
        shaderChangeCompleted = false;
        isWaitingToReturnCamera = true;
        isReturningFromVictoryCamera = false;
        float returnStartDeadline = Time.time + maxShaderWideShotDuration;
        StartCoroutine(ReturnCameraAfterShader(returnStartDeadline));
        ShaderSize = true;
    }

    private IEnumerator ReturnCameraAfterShader(float returnStartDeadline)
    {
        while (!shaderChangeCompleted && Time.time < returnStartDeadline)
            yield return null;

        if (shaderChangeCompleted)
        {
            float returnTime = Mathf.Min(
                Time.time + postShaderCameraHoldDuration,
                returnStartDeadline);

            while (Time.time < returnTime)
                yield return null;
        }

        isWaitingToReturnCamera = false;

        if (cameraMovement2 != null && cameraMovement2.IsAtVictoryWideShot)
        {
            isReturningFromVictoryCamera = true;
            if (!cameraMovement2.ReturnFromVictoryCamera(PlayVictoryVideo))
            {
                isReturningFromVictoryCamera = false;
                CompleteVictorySequence();
            }
            yield break;
        }

        CompleteVictorySequence();
    }

    private void PlayVictoryVideo()
    {
        if (victoryVideoPlayer == null || victoryVideoOverlay == null || victoryVideoPlayer.clip == null)
        {
            Debug.LogError("Assign the victory video player, its clip, and the video overlay.", this);
            PlayVictoryJumps();
            return;
        }

        victoryVideoPlayer.loopPointReached -= OnVictoryVideoFinished;
        victoryVideoPlayer.prepareCompleted -= OnVictoryVideoPrepared;
        victoryVideoPlayer.errorReceived -= OnVictoryVideoError;
        victoryVideoPlayer.loopPointReached += OnVictoryVideoFinished;
        victoryVideoPlayer.errorReceived += OnVictoryVideoError;

        if (victoryVideoPlayer.isPrepared)
        {
            StartVictoryVideo(victoryVideoPlayer);
        }
        else
        {
            victoryVideoPlayer.prepareCompleted += OnVictoryVideoPrepared;
            victoryVideoPlayer.Prepare();
        }
    }

    private void OnVictoryVideoPrepared(VideoPlayer source)
    {
        source.prepareCompleted -= OnVictoryVideoPrepared;
        StartVictoryVideo(source);
    }

    private void StartVictoryVideo(VideoPlayer source)
    {
        victoryVideoOverlay.SetActive(true);
        source.Play();
    }

    private void OnVictoryVideoFinished(VideoPlayer source)
    {
        StopListeningToVictoryVideo(source);
        victoryVideoOverlay.SetActive(false);
        PlayVictoryJumps();
    }

    private void OnVictoryVideoError(VideoPlayer source, string message)
    {
        StopListeningToVictoryVideo(source);
        victoryVideoOverlay.SetActive(false);
        Debug.LogError($"Victory video playback failed: {message}", source);
        PlayVictoryJumps();
    }

    private void StopListeningToVictoryVideo(VideoPlayer source)
    {
        source.loopPointReached -= OnVictoryVideoFinished;
        source.prepareCompleted -= OnVictoryVideoPrepared;
        source.errorReceived -= OnVictoryVideoError;
    }

    private void PlayVictoryJumps()
    {
        Animator npcAnimator = null;
        if (activeNpc != null)
        {
            npcAnimator = activeNpc.GetComponent<Animator>();
        }

        StartCoroutine(PlayVictoryJumps(npcAnimator));
    }

    private IEnumerator PlayVictoryJumps(Animator npcAnimator)
    {
        Coroutine aikoJump = null;
        if (npcAnimator != null)
        {
            npcAnimator.SetTrigger("Victory");
            aikoJump = StartCoroutine(WaitForAikoJump(npcAnimator));
        }

        yield return playerMovement.PlayVictoryJump();
        if (aikoJump != null) yield return aikoJump;

        CompleteVictorySequence();
        SceneManager.LoadScene("EndGame");
    }

    private IEnumerator WaitForAikoJump(Animator npcAnimator)
    {
        int victoryStateHash = Animator.StringToHash("Base Layer.rig|Jump");
        float stateEntryWait = 0f;

        while (npcAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash != victoryStateHash)
        {
            stateEntryWait += Time.deltaTime;
            if (stateEntryWait >= 2f)
            {
                Debug.LogWarning("Aiko's victory jump state did not start.", npcAnimator);
                yield break;
            }

            yield return null;
        }

        while (npcAnimator.IsInTransition(0) ||
               npcAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash == victoryStateHash)
        {
            yield return null;
        }
    }

    private void CompleteVictorySequence()
    {
        if (playerMovement != null) playerMovement.SetCanMove(true);
        isVictorySequenceRunning = false;
        isWaitingToReturnCamera = false;
        isReturningFromVictoryCamera = false;
        shaderChangeCompleted = false;
    }

    public void StartCollection()
    {
        energyOrbController.gameObject.SetActive(true);
        energyOrbController.SetActiveOrbs();
    }

    public void EndCollection()
    {
        energyOrbController.gameObject.SetActive(false);
    }

    public void HandleCollection(bool collect)
    {
        if (collect)
        {
            if (hasOrb) return;

            StartCollection();
            hasOrb = true;
            return;
        }

        if (hasOrb) EndCollection();
    }

    private IEnumerator BuildVictory()
    {
        yield return new WaitForSeconds(3f);
        ChangeWorldState(true);
    }
}
