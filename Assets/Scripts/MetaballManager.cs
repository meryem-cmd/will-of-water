using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The states of the stream (the HUD, audio and the Director can read MetaballManager.State)
public enum StreamState { Flowing, Jumping, Misting, Slowed, Eroding }

public class MetaballManager : MonoBehaviour
{
    // List of metaballs (the water droplets)
    private static List<Metaball2D> metaballs = new List<Metaball2D>();

    #region Settings/Public variables
    public static float waterSpeed;                              // static copy of movementSpeed for Wwise
    public static float WaterPercent { get; private set; }       // water left, 0 to 100
    public static StreamState State { get; private set; }

    // Hazards (HotRock, ThornCrack, SandSlide, SunZone) report here. HUD, audio, the Director and telemetry can subscribe.
    public static event System.Action<string, int> OnHazardHit;    // hazard name, droplets lost
    public static int hazardHits = 0;                              // number of hazard hits in this run
    private static float lastHazardHitTime = -10f;
    private static float hazardSpeedMultiplier = 1f;               // sand slide slows the stream with this
    private static float hazardSpeedTimer = 0f;

    [Header("Movement")]
    public bool move = false;
    public bool control = false;
    [Tooltip("Only used if the camera has no TransformMovement. Normally the water follows the camera speed.")]
    public float defaultMovementSpeed = 7.25f;
    public float movementSpeed;
    public float timeUntilMove = 2.5f;
    public float timeUntilControlsEnable = 5.5f;

    [Header("Water (health)")]
    public Slider waterMeter;
    [Tooltip("Biggest number of droplets seen = 100% water (filled in automatically while playing)")]
    public int startDroplets;

    [Header("Will")]
    public float maxWill = 100f;
    public float will = 100f;
    public float regenPerSecond = 1f;
    [Tooltip("This is the Will bar (old name kept so the scene reference does not break)")]
    public Slider waterInfluencingAbilityMeter;

    [Header("Ability costs")]
    public float jumpCost = 10f;
    public float mistCost = 30f;
    public float slowCostPerSecond = 5f;
    public float erodeCostPerSecond = 8f;      // used later by the Erode script

    [Header("Jump (Space)")]
    public float jumpVelocity = 8f;
    public int jumpSteps = 3;
    public float jumpTimeout = 1.5f;

    [Header("Slow (hold Left Shift)")]
    [Range(0.1f, 1f)] public float slowMultiplier = 0.4f;
    public float slowChangeRate = 2f;

    [Header("Keep up with the camera")]
    [Tooltip("Where the water likes to be, compared to the middle of the screen (negative = a little behind the middle)")]
    public float homeOffset = -2f;
    [Tooltip("How much faster the water goes when it is behind. 0 = switched off")]
    public float catchUpStrength = 1.5f;
    public float maxCatchUp = 4f;

    [Header("Fly (hold W / Up Arrow to go up, S / Down Arrow to go down)")]
    [Tooltip("Fly is not in the Will of Water proposal. It is kept from Plumbing so the game stays playable. Untick to remove it.")]
    public bool allowFly = true;
    public float flySpeed = 3.5f;
    public float flyCostPerSecond = 15f;

    [Header("Mist (M)")]
    public float mistDuration = 2.5f;

    [Header("Erode (hold E)")]
    [Tooltip("How far in front of the water a clay wall can be and still be eroded")]
    public float erodeRange = 3f;
    [Tooltip("Writes a message in the Console when E is pressed but nothing is eroded (to find out why)")]
    public bool debugErode = true;

    [Header("Misc")]
    public AK.Wwise.RTPC speedOfWaterRTPC;
    #endregion

    #region Internal variables
    private TransformMovement cameraMovement;
    private float speedMultiplier = 1f;
    private float surgeMultiplier = 1f;
    private float surgeTimer = 0f;
    private bool slowing = false;
    private bool slowLocked = false;
    private bool flying = false;
    private float flyDirection = 0f;
    private bool misting = false;
    private bool eroding = false;
    private bool erodeLocked = false;
    private float debugTimer = 0f;
    private float mistTimer = 0f;
    private float savedGravity = 1f;
    private float lastJumpTime = -100f;
    private int jumpStepsLeft = 0;
    private static bool onGround = true;
    private static int onGroundMetaballs = 0;
    #endregion

    void Awake()
    {
        movementSpeed = defaultMovementSpeed;
        will = maxWill;
        State = StreamState.Flowing;
        WaterPercent = 100f;
        onGround = true;
        onGroundMetaballs = 0;
        hazardHits = 0;
        hazardSpeedMultiplier = 1f;
        hazardSpeedTimer = 0f;
        Invoke("AllowMove", timeUntilMove);
        Invoke("EnableControls", timeUntilControlsEnable);
    }

    void Start()
    {
        if (Camera.main != null)
            cameraMovement = Camera.main.GetComponent<TransformMovement>();
        if (waterInfluencingAbilityMeter != null)
        {
            waterInfluencingAbilityMeter.minValue = 0f;
            waterInfluencingAbilityMeter.maxValue = maxWill;
            waterInfluencingAbilityMeter.value = will;
        }
        if (waterMeter != null)
        {
            waterMeter.minValue = 0f;
            waterMeter.maxValue = 100f;
            waterMeter.value = 100f;
        }
    }

    #region Enable/Disable methods
    public void EnableControls() { control = true; }
    public void DisableControls() { control = false; }
    public void AllowMove() { move = true; }
    public void DisallowMove() { move = false; }
    #endregion

    #region Will system
    // Pay a one-off cost. Returns false (and pays nothing) if there is not enough Will.
    public bool TrySpendWill(float amount)
    {
        if (will < amount)
            return false;
        will -= amount;
        return true;
    }

    // Pay a cost per second (call it every frame while the ability is held).
    public bool SpendWillOverTime(float perSecond)
    {
        float cost = perSecond * Time.deltaTime;
        if (will < cost)
            return false;
        will -= cost;
        return true;
    }

    // For dew drops
    public void AddWill(float amount)
    {
        will = Mathf.Min(maxWill, will + amount);
    }

    // Old Plumbing method. Obstacles do not give Will any more, but old scripts still call this.
    public void AddInfluencingAbility() { }
    #endregion

    #region Old Plumbing controls (kept empty because the PlayerInput in the scene still calls them)
    public void OnSpeed(InputAction.CallbackContext context) { }
    public void OnFly(InputAction.CallbackContext context) { }
    public void OnSpace(InputAction.CallbackContext context) { }
    #endregion

    #region Jump
    public void OnJump()
    {
        if (misting)
            return;
        if (!onGround && Time.time < lastJumpTime + jumpTimeout)
            return;
        if (!TrySpendWill(jumpCost))
            return;
        DoJump();
    }

    // Free jump (used by the restless behaviour)
    public void Hop()
    {
        if (misting)
            return;
        DoJump();
    }

    private void DoJump()
    {
        lastJumpTime = Time.time;
        jumpStepsLeft = jumpSteps;
        onGround = false;
        onGroundMetaballs = 0;
        foreach (var metaball in metaballs)
        {
            metaball.Jumped();
        }
    }

    public static void OnGround()
    {
        if (++onGroundMetaballs >= metaballs.Count)
            onGround = true;
    }
    #endregion

    #region Mist
    private void StartMist()
    {
        if (misting)
            return;
        if (!TrySpendWill(mistCost))
            return;
        misting = true;
        mistTimer = mistDuration;
        if (metaballs.Count > 0)
        {
            Rigidbody2D first = metaballs[0].GetComponent<Rigidbody2D>();
            if (first != null && first.gravityScale > 0f)
                savedGravity = first.gravityScale;
        }
        SetMistPhysics(true);
    }

    private void EndMist()
    {
        misting = false;
        SetMistPhysics(false);
    }

    // In mist the droplets float (no gravity) and turn into triggers, so hazards and the ground do not touch them.
    private void SetMistPhysics(bool on)
    {
        foreach (var metaball in metaballs)
        {
            Rigidbody2D rb = metaball.GetComponent<Rigidbody2D>();
            Collider2D col = metaball.GetComponent<Collider2D>();
            if (rb != null)
                rb.gravityScale = on ? 0f : savedGravity;
            if (col != null)
                col.isTrigger = on;
        }
    }
    #endregion

    // Used by the restless behaviour: go faster for a few seconds
    public void Surge(float multiplier, float seconds)
    {
        surgeMultiplier = multiplier;
        surgeTimer = seconds;
    }

    #region Update methods
    // Controls and values are handled here
    void Update()
    {
        // 1) Read the keys
        Keyboard kb = Keyboard.current;
        bool wantSlow = false;
        bool wantErode = false;
        float flyInput = 0f;
        if (control && kb != null)
        {
            if (kb.spaceKey.wasPressedThisFrame)
                OnJump();
            if (kb.mKey.wasPressedThisFrame)
                StartMist();
            if (debugErode && kb.eKey.wasPressedThisFrame)
                Debug.Log("ERODE DEBUG: E key received. controls enabled = " + control);
            wantSlow = kb.leftShiftKey.isPressed;
            wantErode = kb.eKey.isPressed;
            if (allowFly)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed)
                    flyInput += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed)
                    flyInput -= 1f;
            }
        }

        // 2) Slow costs Will every second. If Will runs out, release the key and press again.
        if (!wantSlow)
            slowLocked = false;
        slowing = false;
        if (wantSlow && !slowLocked && !misting)
        {
            if (SpendWillOverTime(slowCostPerSecond))
                slowing = true;
            else
                slowLocked = true;
        }

        // 2a) Erode costs Will every second and wears away the clay wall in front of the water.
        //     If Will runs out, release the key and press again.
        if (!wantErode)
            erodeLocked = false;
        eroding = false;
        if (wantErode && !erodeLocked && !misting && !slowing)
        {
            ClayWall wall = FindWallToErode();
            if (wall != null)
            {
                if (SpendWillOverTime(erodeCostPerSecond))
                {
                    eroding = true;
                    wall.Erode(Time.deltaTime);
                }
                else
                {
                    erodeLocked = true;
                }
            }
        }

        if (debugErode && wantErode && !eroding)
        {
            debugTimer -= Time.deltaTime;
            if (debugTimer <= 0f)
            {
                debugTimer = 1f;
                Debug.Log("ERODE DEBUG: E is held but nothing is eroded. walls in scene = " + ClayWall.All.Count +
                          ", droplets = " + metaballs.Count + ", will = " + will.ToString("F0") +
                          ", locked = " + erodeLocked + ", misting = " + misting + ", slowing = " + slowing +
                          ", wall in range = " + (FindWallToErode() != null));
            }
        }

        // 2b) Fly costs Will every second too
        flying = false;
        if (flyInput != 0f && !misting && SpendWillOverTime(flyCostPerSecond))
        {
            flying = true;
            flyDirection = flyInput;
        }

        // 3) Will refills slowly (not while slowing or flying)
        if (!slowing && !flying && !eroding)
            will = Mathf.Min(maxWill, will + regenPerSecond * Time.deltaTime);

        // 4) Mist timer
        if (misting)
        {
            mistTimer -= Time.deltaTime;
            if (mistTimer <= 0f)
                EndMist();
        }

        // 5) Speed: the water follows the camera, slow makes it fall behind
        float target = slowing ? slowMultiplier : 1f;
        speedMultiplier = Mathf.MoveTowards(speedMultiplier, target, slowChangeRate * Time.deltaTime);
        if (surgeTimer > 0f)
        {
            surgeTimer -= Time.deltaTime;
            if (surgeTimer <= 0f)
                surgeMultiplier = 1f;
        }
        float cameraSpeed = cameraMovement != null ? cameraMovement.CurrentSpeed : 0f;
        float baseSpeed = cameraSpeed > 0f ? cameraSpeed : defaultMovementSpeed;

        // If the water is behind the camera (after slowing down, or when it got stuck), it speeds up a little to catch up.
        float catchUp = 0f;
        if (!slowing && catchUpStrength > 0f && metaballs.Count > 0 && Camera.main != null)
        {
            float sumX = 0f;
            foreach (var metaball in metaballs)
                sumX += metaball.transform.position.x;
            float averageX = sumX / metaballs.Count;
            float behind = (Camera.main.transform.position.x + homeOffset) - averageX;
            if (behind > 0.5f)
                catchUp = Mathf.Min(maxCatchUp, (behind - 0.5f) * catchUpStrength);
        }

        // Sand slide drag (it asks for it again every physics step while the stream is inside)
        if (hazardSpeedTimer > 0f)
        {
            hazardSpeedTimer -= Time.deltaTime;
            if (hazardSpeedTimer <= 0f)
                hazardSpeedMultiplier = 1f;
        }

        movementSpeed = (baseSpeed * speedMultiplier * surgeMultiplier + catchUp) * hazardSpeedMultiplier;

        // 6) State
        if (misting)
            State = StreamState.Misting;
        else if (eroding)
            State = StreamState.Eroding;
        else if (slowing)
            State = StreamState.Slowed;
        else if (!onGround || flying)
            State = StreamState.Jumping;
        else
            State = StreamState.Flowing;

        // 7) Water (health) in percent
        if (metaballs.Count > startDroplets)
            startDroplets = metaballs.Count;
        WaterPercent = startDroplets > 0 ? Mathf.Clamp(metaballs.Count * 100f / startDroplets, 0f, 100f) : 100f;

        // 8) Bars and audio
        if (waterInfluencingAbilityMeter != null)
            waterInfluencingAbilityMeter.value = will;
        if (waterMeter != null)
            waterMeter.value = WaterPercent;
        waterSpeed = movementSpeed;
        speedOfWaterRTPC.SetGlobalValue(MetaballManager.waterSpeed);
    }

    // Physics (movement) is handled here
    void FixedUpdate()
    {
        if (!move)
            return;
        bool jumping = jumpStepsLeft > 0;
        if (jumping)
            jumpStepsLeft--;
        foreach (var metaball in metaballs)
        {
            Rigidbody2D rb = metaball.GetComponent<Rigidbody2D>();
            Vector2 velocity = new Vector2(movementSpeed, rb.velocity.y);
            if (misting)
            {
                velocity.y = 0f;
                // droplets are triggers in Mist, so a clay wall has to stop them by code
                if (ClayWall.BlocksMistAt(metaball.transform.position.x))
                    velocity.x = 0f;
            }
            else if (jumping)
                velocity.y = Mathf.Max(rb.velocity.y, jumpVelocity);
            else if (flying)
                velocity.y = flyDirection * flySpeed;
            rb.velocity = velocity;
        }
    }
    #endregion

    // A wall can be eroded when at least one droplet is just in front of it.
    // (We do not use the droplet that is furthest ahead: droplets can jump over the wall and be ahead of it.)
    private ClayWall FindWallToErode()
    {
        ClayWall best = null;
        float bestLeft = float.MaxValue;
        foreach (ClayWall wall in ClayWall.All)
        {
            if (!wall.IsIntact)
                continue;
            float left = wall.LeftEdge;
            if (left >= bestLeft)
                continue;
            foreach (var metaball in metaballs)
            {
                float gap = left - metaball.transform.position.x;
                if (gap >= -0.5f && gap <= erodeRange)
                {
                    best = wall;
                    bestLeft = left;
                    break;
                }
            }
        }
        return best;
    }

    // The x position of the droplet that is furthest ahead
    private float FrontX()
    {
        if (metaballs.Count == 0)
            return 0f;
        float front = float.MinValue;
        foreach (var metaball in metaballs)
            front = Mathf.Max(front, metaball.transform.position.x);
        return front;
    }

    #region Hazard methods
    // Water is lost when a droplet is destroyed. Returns true if this droplet was really lost now.
    public static bool LoseDroplet(Metaball2D droplet)
    {
        if (droplet == null || !droplet.collider.enabled)
            return false;                       // already lost this frame
        droplet.collider.enabled = false;       // no more contacts
        Destroy(droplet.gameObject);
        return true;
    }

    // Used by the sun zone: lose some random droplets. Returns how many were lost.
    public static int LoseRandomDroplets(int count)
    {
        int lost = 0;
        for (int i = 0; i < count && metaballs.Count > 0; i++)
        {
            Metaball2D droplet = metaballs[Random.Range(0, metaballs.Count)];
            if (LoseDroplet(droplet))
                lost++;
        }
        return lost;
    }

    public static void ReportHazardHit(string hazardName, int dropletsLost)
    {
        if (Time.time - lastHazardHitTime > 0.5f)
            hazardHits++;                       // several droplets in one moment count as one hit
        lastHazardHitTime = Time.time;
        if (OnHazardHit != null)
            OnHazardHit(hazardName, dropletsLost);
    }

    // Used by the sand slide: slow the stream down (call it every physics step while inside)
    public static void ApplyDrag(float multiplier)
    {
        hazardSpeedMultiplier = Mathf.Min(hazardSpeedMultiplier, multiplier);
        hazardSpeedTimer = 0.15f;
    }
    #endregion

    #region Metaball management methods
    public static void AddMetaball(Metaball2D metaball)
    {
        metaballs.Add(metaball);
    }

    public static List<Metaball2D> GetMetaballs()
    {
        return metaballs;
    }

    public static void RemoveMetaball(Metaball2D metaball)
    {
        metaballs.Remove(metaball);
        if (metaballs.Count == 0)
        {
            try
            {
                FindObjectOfType<GameManager>().LoseGame();
            }
            catch (System.NullReferenceException) { }
        }
    }
    #endregion
}