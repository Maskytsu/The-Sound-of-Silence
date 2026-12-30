using DG.Tweening;
using FMOD.Studio;
using FMODUnity;
using NaughtyAttributes;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [ShowNativeProperty] public bool IsHidding => Application.isPlaying && !CanStandUp();
    [ShowNativeProperty] public bool IsDashing => _isDashing;
    [ShowNativeProperty] public float CurrentSpeed => _speed;

    [Header("Player Objects")]
    [SerializeField] private Transform _player;
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private Transform _playerCamera;
    [SerializeField] private PlayerEquipment _playerEquipment;
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private PlayerCatchedHandler _playerCatchedHandler;

    [Header("Gravity Parameters")]
    [SerializeField] private float _pullingVelocity = 40f;
    [SerializeField] private LayerMask _groundMask;

    [Header("Movement Speed Parameters")]
    [SerializeField] private float _walkSpeed = 3.0f;
    [SerializeField] private float _crouchSpeed = 1.75f;
    [SerializeField] private float _slowSpeedMultiplier = 0.75f;

    [Header("Dash")]
    [SerializeField] private float _dashSpeedMultiplier = 3.0f;
    [SerializeField] private float _exhaustSpeedMultiplier = 0.5f;
    [Space]
    [SerializeField] private float _dashFullSpeedDuration = 0.6f;
    [SerializeField] private float _dashCooldownDuration = 5.0f;
    [Space]
    [SerializeField] private float _dashBuildUpDuration = 0.2f;
    [SerializeField] private float _dashToExhaustDuration = 0.2f;
    [SerializeField] private float _dashToRegularDuration = 0.2f;

    [Header("Sensivity Parameters")]
    [SerializeField] private float _baseMouseSensivity = 0.1f;

    [Header("Crouching Parameters")]
    [SerializeField] private float _crouchHeight = 1.5f;
    [SerializeField] private float _timeBetweenHeights = 0.6f;
    [SerializeField] private float _crouchSoundActivationDelay = 0.5f;
    [Tooltip("Offset between camera position and top of the character controller")]
    [SerializeField] private float _cameraTopOffset = 0.4f;
    [SerializeField] private LayerMask _stairsMask;

    [Header("Debugging")]
    [SerializeField] private float _debugSprintSpeed = 10.0f;
    [SerializeField] private bool _debugEulerAngles = false;

    private float _standHeight;
    private float _slowWalkSpeed;
    private float _slowCrouchSpeed;
    private float _speed;
    private float _currentXRotation;
    private bool _inMoveAnimation = false;
    private bool _inRotateAnimation = false;
    private float _currentPullingVelocity;
    private Coroutine _crouchCoroutine;
    private Coroutine _standUpCoroutine;
    private bool _isCrouching = false;
    private float _crouchAnimationTime;
    //private Coroutine _moveCameraCoroutine;
    private bool _cameraIsUp = false;
    private float _baseCameraPosY;

    private Coroutine _dashCoroutine;
    private Tween _dashMultiplierTween;
    private bool _isDashing = false;
    private bool _isDashLocked = false;
    private bool _isDashAtCooldown = false;
    private Vector3 _dashDirectionVector;

    private float _currentDashSpeedMultiplier = 1.0f;
    private bool _isDebugSprintActive = false;
    private bool _isDebugNoClipActive = false;

    private EventInstance _crouchAudioInstance;

    private PlayerInputActions.PlayerMovementMapActions PlayerMovementMap => InputProvider.Instance.PlayerMovementMap;
    private PlayerInputActions.PlayerCameraMapActions PlayerCameraMap => InputProvider.Instance.PlayerCameraMap;
    private PlayerInputActions.DebugMapActions DebugMap => InputProvider.Instance.DebugMap;

    private float CappedUnscaledDeltaTime => Mathf.Min(Time.unscaledDeltaTime, 0.2f);
    private float CappedDeltaTime => Mathf.Min(Time.deltaTime, 0.2f);
    private float MouseSensitivity => Settings.Instance.CameraSensitivity.Value * _baseMouseSensivity;

    private bool IsCrouchingOrInBetween => _isCrouching || _crouchCoroutine != null || _standUpCoroutine != null;

    //adding + 0.2f for better walking on stair slopes 
    private bool IsGrounded => Physics.CheckSphere(_groundCheck.position, _characterController.radius + 0.2f, _groundMask);
    private bool IsOnStairs => Physics.CheckSphere(_groundCheck.position, _characterController.radius + 0.2f, _stairsMask, QueryTriggerInteraction.Collide);

    private void Awake()
    {
        _standHeight = _characterController.height;
        _slowWalkSpeed = _walkSpeed * _slowSpeedMultiplier;
        _slowCrouchSpeed = _crouchSpeed * _slowSpeedMultiplier;
        _speed = _walkSpeed;
        _currentXRotation = XRotationVectorFromEulers(_playerCamera.localEulerAngles).x;
        _baseCameraPosY = _playerCamera.localPosition.y;
    }

    private void Start()
    {
        PlayerMovementMap.Dash.performed += TryActivateDash;
        DebugMap.ToggleSprint.performed += ToggleDebugSprint;
        DebugMap.ToggleNoClip.performed += ToggleDebugNoClip;
        _playerCatchedHandler.OnPlayerCatched += HandlePlayerCatched;
    }

    private void Update()
    {
        ManageMouseRotation();
        CalculateMovementSpeed();
        if (!_isDebugNoClipActive)
        {
            ManageMovement();
            CreateGravity();
            ManageCrouching();
        }
        else
        {
            ManageNoClipMovement();
        }

        if (_debugEulerAngles) Debug.Log(_player.eulerAngles);
    }

    private void OnDestroy()
    {
        _crouchAudioInstance.Stop(false);
        _crouchAudioInstance.release();

        StopAllCoroutines();
        PlayerMovementMap.Dash.performed -= TryActivateDash;
        DebugMap.ToggleSprint.performed -= ToggleDebugSprint;
        DebugMap.ToggleNoClip.performed -= ToggleDebugNoClip;
        _playerCatchedHandler.OnPlayerCatched -= HandlePlayerCatched;
    }

    public void SetCharacterController(bool enabled)
    {
        if (!_isDebugNoClipActive) _characterController.enabled = enabled;
    }

    public void SetDashLocked(bool isLocked)
    {
        _isDashLocked = isLocked;
    }

    #region Public rotation and movement methods
    public void SetTransformInstant(PlayerTargetTransform targetTransform, bool autoHandleCharacterController)
    {
        DOTween.Kill(_player);
        DOTween.Kill(_playerCamera);
        StopAllCoroutines();
        _inRotateAnimation = false;
        _inMoveAnimation = false;

        if (autoHandleCharacterController) SetCharacterController(false);
        _player.position = targetTransform.Position;
        RotateCharacter(targetTransform.Rotation);
        if (autoHandleCharacterController) SetCharacterController(true);
    }

    /// <summary>
    /// Duration means that this coroutine will take this long. 
    /// Speed means that the character will move with this speed so duration depends on the distance.
    /// Base speed is (IDK YET).
    /// </summary>
    public IEnumerator SetTransformAnimation(PlayerTargetTransform targetTransform, float duration, bool speedInsteadOfDuration = false)
    {
        StartCoroutine(MoveCharacterAnimation(targetTransform.Position, duration, speedInsteadOfDuration));
        yield return StartCoroutine(RotateCharacterAnimation(targetTransform.Rotation, duration, speedInsteadOfDuration));
    }

    /// <summary>
    /// Duration means that this coroutine will take this long. 
    /// Speed means that the character will move with this speed so duration depends on the distance.
    /// Base speed is (IDK YET).
    /// </summary>
    public IEnumerator MoveCharacterAnimation(Vector3 targetPosition, float duration, bool speedInsteadOfDuration = false)
    {
        if (_inMoveAnimation)
        {
            Debug.LogError("Already moving.");
            yield break;
        }

        _inMoveAnimation = true;

        Tween moveTween = _player.DOMove(targetPosition, duration).SetEase(Ease.InOutSine);
        if (speedInsteadOfDuration) moveTween.SetSpeedBased();

        while (moveTween.IsPlaying())
        {
            yield return null;
        }

        _inMoveAnimation = false;
    }

    /// <summary>
    /// Duration means that this coroutine will take this long. 
    /// Speed means that the character will rotate with this speed so duration depends on the distance.
    /// Base speed is (IDK YET).
    /// </summary>
    public IEnumerator RotateCharacterAnimation(Vector3 targetRotation, float duration, bool speedInsteadOfDuration = false)
    {
        if (_inRotateAnimation)
        {
            Debug.LogError("Already rotating.");
            yield break;
        }

        _inRotateAnimation = true;

        Vector3 yRotationVector = targetRotation;
        yRotationVector.x = 0;
        Vector3 xRotationVector = XRotationVectorFromEulers(targetRotation);

        Tween rotationYTween = _player.DORotate(yRotationVector, duration).SetEase(Ease.InOutSine);
        Tween rotationXTween = _playerCamera.DOLocalRotate(xRotationVector, duration).SetEase(Ease.InOutSine);

        if (speedInsteadOfDuration)
        {
            rotationYTween.SetSpeedBased();
            rotationXTween.SetSpeedBased();
        }

        yield return null;
        while ((rotationYTween.IsActive() && rotationYTween.IsPlaying()) || (rotationXTween.IsActive() && rotationXTween.IsPlaying()))
        {
            yield return null;
        }

        _currentXRotation = Mathf.Clamp(xRotationVector.x, -90f, 90f);
        _playerCamera.localRotation = Quaternion.Euler(_currentXRotation, 0, 0);

        _inRotateAnimation = false;
    }

    public void RotateCharacter(Vector3 targetRotation)
    {
        Vector3 yRotationVector = targetRotation;
        yRotationVector.x = 0;
        Vector3 xRotationVector = XRotationVectorFromEulers(targetRotation);

        _player.rotation = Quaternion.Euler(yRotationVector);
        _currentXRotation = Mathf.Clamp(xRotationVector.x, -90f, 90f);
        _playerCamera.localRotation = Quaternion.Euler(_currentXRotation, 0, 0);
    }
    #endregion

    private Vector3 XRotationVectorFromEulers(Vector3 rotation)
    {
        Vector3 xRotationVector;

        //eulers are (0)-(360)a but regular rotation is (0)-(180) and (-180)-(0)
        if (rotation.x > 180)
        {
            xRotationVector = Vector3.zero;
            xRotationVector.x = rotation.x - 360f;
        }
        else
        {
            xRotationVector = Vector3.zero;
            xRotationVector.x = rotation.x;
        }

        return xRotationVector;
    }

    private void ManageMouseRotation()
    {
        /*
        if (!_inRotateAnimation)
        {
            //move camera up or down
            float mouseY = PlayerCameraMap.MouseY.ReadValue<float>() * MouseSensitivity * CappedUnscaledDeltaTime;
            _currentXRotation -= mouseY;
            _currentXRotation = Mathf.Clamp(_currentXRotation, -90, 90);
            _playerCamera.localRotation = Quaternion.Euler(_currentXRotation, 0, 0);

            //rotate whole player object left or right
            float mouseX = PlayerCameraMap.MouseX.ReadValue<float>() * MouseSensitivity * CappedUnscaledDeltaTime;
            transform.Rotate(Vector3.up * mouseX);
        }
        */

        //AI FIX v
        if (_inRotateAnimation) return;

        float mouseY = PlayerCameraMap.MouseY.ReadValue<float>() * MouseSensitivity;
        _currentXRotation -= mouseY;
        _currentXRotation = Mathf.Clamp(_currentXRotation, -90f, 90f);

        _playerCamera.localRotation = Quaternion.Euler(_currentXRotation, 0f, 0f);

        float mouseX = PlayerCameraMap.MouseX.ReadValue<float>() * MouseSensitivity;
        _player.Rotate(Vector3.up * mouseX);
    }

    private void CalculateMovementSpeed()
    {
        bool handsAreEmpty = _playerEquipment.HandsAreEmpty;

        if (_isDebugSprintActive) _speed = _debugSprintSpeed;
        else if (!IsCrouchingOrInBetween && handsAreEmpty) _speed = _walkSpeed;
        else if (!IsCrouchingOrInBetween && !handsAreEmpty) _speed = _slowWalkSpeed;
        else if (IsCrouchingOrInBetween && handsAreEmpty) _speed = _crouchSpeed;
        else if (IsCrouchingOrInBetween && !handsAreEmpty) _speed = _slowCrouchSpeed;

        _speed *= _currentDashSpeedMultiplier;
    }

    private void ManageMovement()
    {
        if (_isDashing)
        {
            _characterController.Move(_dashDirectionVector * _speed * CappedUnscaledDeltaTime);
            return;
        }

        Vector2 inputVector = PlayerMovementMap.Movement.ReadValue<Vector2>();
        Vector3 movement = transform.right * inputVector.x + transform.forward * inputVector.y;
           
        if (inputVector != Vector2.zero && IsGrounded)
        {
            _characterController.Move(movement * _speed * CappedUnscaledDeltaTime);
        }
    }

    private void ManageNoClipMovement()
    {
        Vector2 inputVector = PlayerMovementMap.Movement.ReadValue<Vector2>();
        Vector3 movement = transform.right * inputVector.x + _playerCamera.forward * inputVector.y;

        if (inputVector != Vector2.zero)
        {
            transform.position += movement * _speed * 2.0f * CappedUnscaledDeltaTime;
        }
    }

    private void HandlePlayerCatched()
    {
        if (_dashCoroutine != null) StopCoroutine(_dashCoroutine);
        _dashMultiplierTween?.Kill();
        HUD.Instance.Exhaust.InstantEndEffect();
        _currentDashSpeedMultiplier = 1.0f;
    }

    private void TryActivateDash(InputAction.CallbackContext context)
    {
        if (_isDashing || _isDashAtCooldown || !GameState.Instance.LeapUnlocked || _isDashLocked)
        {
            return;
        }

        var inputVector = PlayerMovementMap.Movement.ReadValue<Vector2>();
        var directionVector = inputVector == Vector2.zero ? Vector2.up : inputVector;
        _dashDirectionVector = transform.right * directionVector.x + transform.forward * directionVector.y;

        _dashCoroutine = StartCoroutine(ExecuteDash());
    }

    private IEnumerator ExecuteDash()
    {
        Tween SpeedTween(float targetSpeed, float duration) => DOTween.To(
            () => _currentDashSpeedMultiplier, 
            x => _currentDashSpeedMultiplier = x, 
            targetSpeed, duration);

        ExhaustEffect exhaust = HUD.Instance.Exhaust;
        float regularSpeedMultiplier = 1.0f;

        _isDashing = true;
        _currentDashSpeedMultiplier = regularSpeedMultiplier;

        RuntimeManager.PlayOneShot(FmodEvents.Instance.DashStart);
        RuntimeManager.PlayOneShot(FmodEvents.Instance.DashStartNotMuted);
        _dashMultiplierTween = SpeedTween(_dashSpeedMultiplier, _dashBuildUpDuration);
        while (_dashMultiplierTween.IsActive()) yield return null;

        exhaust.StartEffect(_dashFullSpeedDuration + _dashToExhaustDuration);
        yield return new WaitForSeconds(_dashFullSpeedDuration);

        RuntimeManager.PlayOneShot(FmodEvents.Instance.DashLanding);
        RuntimeManager.PlayOneShot(FmodEvents.Instance.DashLandingNotMuted);
        _dashMultiplierTween = SpeedTween(_exhaustSpeedMultiplier, _dashToExhaustDuration);
        while (_dashMultiplierTween.IsActive()) yield return null;

        var cooldownAudio = RuntimeManager.CreateInstance(FmodEvents.Instance.DashLoopedExhaust);
        cooldownAudio.start();
        _isDashing = false;
        _isDashAtCooldown = true;

        exhaust.EndEffect(_dashCooldownDuration);
        yield return new WaitForSeconds(_dashCooldownDuration);
        cooldownAudio.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        cooldownAudio.release();

        _dashMultiplierTween = SpeedTween(regularSpeedMultiplier, _dashToRegularDuration);
        while (_dashMultiplierTween.IsActive()) yield return null;

        _isDashAtCooldown = false;
        _dashCoroutine = null;
    }

    private void CreateGravity()
    {
        if (_characterController.enabled)
        {
            //there is always some velocity (even if grounded) for smoother transitions
            if (IsGrounded && _currentPullingVelocity > 2)
            {
                _currentPullingVelocity = 2;
            }

            //there is double multiply by time because of how physics equation for gravity works
            _currentPullingVelocity += _pullingVelocity * CappedDeltaTime;
            _characterController.Move(Vector3.down * _currentPullingVelocity * CappedDeltaTime);
        }
    }

    private void ManageCrouching()
    {
        //crouch
        if (!_isCrouching && !IsOnStairs && PlayerMovementMap.Crouch.ReadValue<float>() > 0)
        {
            if (_standUpCoroutine != null)
            {
                StopCoroutine(_standUpCoroutine);
                _standUpCoroutine = null;
            }

            if (_crouchCoroutine == null)
            {
                _crouchCoroutine = StartCoroutine(Crouch());
                _isCrouching = true;
            }
        }

        //stand up (if input or approaching stairs)
        if ((_isCrouching && PlayerMovementMap.Crouch.ReadValue<float>() == 0 && CanStandUp())
            || (_isCrouching && IsOnStairs))
        {
            if (_crouchCoroutine != null)
            {
                StopCoroutine(_crouchCoroutine);
                _crouchCoroutine = null;
            }

            if (_standUpCoroutine == null)
            {
                _standUpCoroutine = StartCoroutine(StandUp());
                _isCrouching = false;
            }
        }
    }

    private IEnumerator Crouch()
    {
        float timeElpased = 0f;

        float targetHeight = _crouchHeight;
        float currentHeight = _characterController.height;

        //calculations in image file
        Vector3 targetCenter = new Vector3(0, (_standHeight / 2) - (_crouchHeight / 2), 0);
        Vector3 currentCenter = _characterController.center;

        //-(_standHeight / 2) is bottom of character when standing
        //(_standHeight - _crouchHeight) is difference between heights so also between bottoms
        //targetPos.y = (bottom when standing) + (difference beetween heights) = (bottom when crouching)
        Vector3 targetGroundCheckPos = new Vector3(
            _groundCheck.localPosition.x,
            -(_standHeight / 2) + (_standHeight - _crouchHeight), 
            _groundCheck.localPosition.z);
        Vector3 currentGroundCheckPos = _groundCheck.localPosition;

        //calculations in image file
        float targetPositionY = _groundCheck.position.y - (_standHeight / 2 - _crouchHeight);
        float currentPositionY = transform.position.y;

        //calculations in image file
        _crouchAnimationTime = (_timeBetweenHeights * (currentHeight - _crouchHeight)) / (_standHeight - _crouchHeight);

        bool playedAudio = false;
        while (timeElpased < _crouchAnimationTime)
        {
            if (!playedAudio && timeElpased > _crouchSoundActivationDelay)
            {
                StartCrouchAudio(FmodEvents.Instance.StartedCrouch);
                playedAudio = true;
            }

            _characterController.height = Mathf.Lerp(currentHeight, targetHeight, timeElpased / _crouchAnimationTime);
            _characterController.center = Vector3.Lerp(currentCenter, targetCenter, timeElpased / _crouchAnimationTime);
            _groundCheck.localPosition = Vector3.Lerp(currentGroundCheckPos, targetGroundCheckPos, timeElpased / _crouchAnimationTime);
            float positionY = Mathf.Lerp(currentPositionY, targetPositionY, timeElpased / _crouchAnimationTime);
            transform.position = new Vector3(transform.position.x, positionY, transform.position.z);

            //this is intentionally regular delta time to prevent animation when game is paused
            timeElpased += CappedDeltaTime;
            yield return null;
        }

        _characterController.height = targetHeight;
        _characterController.center = targetCenter;
        _groundCheck.localPosition = targetGroundCheckPos;
        transform.position = new Vector3(transform.position.x, targetPositionY, transform.position.z);

        _crouchCoroutine = null;
    }

    private IEnumerator StandUp()
    {
        float timeElpased = 0f;

        float targetHeight = _standHeight;
        float currentHeight = _characterController.height;

        Vector3 targetCenter = Vector3.zero;
        Vector3 currentCenter = _characterController.center;

        //-(_standHeight / 2) is bottom of character when standing
        Vector3 targetGoundCheckPosition = new Vector3(
            _groundCheck.localPosition.x,
            -(_standHeight / 2),
            _groundCheck.localPosition.z);
        Vector3 currentGroundCheckPosition = _groundCheck.localPosition;

        //calculations in image file
        float targetPositionY = _groundCheck.position.y + (_standHeight / 2);
        float currentPositionY = transform.position.y;

        //calculations in image file
        _crouchAnimationTime = (_timeBetweenHeights * (_standHeight - currentHeight)) / (_standHeight - _crouchHeight);

        bool playedAudio = false;
        while (timeElpased < _crouchAnimationTime)
        {
            if (!CanStandUp())
            {
                _isCrouching = true;
                _standUpCoroutine = null;
                yield break;
            }

            if (!playedAudio && timeElpased > _crouchSoundActivationDelay)
            {
                StartCrouchAudio(FmodEvents.Instance.StoppedCrouch);
                playedAudio = true;
            }

            _characterController.height = Mathf.Lerp(currentHeight, targetHeight, timeElpased / _crouchAnimationTime);
            _characterController.center = Vector3.Lerp(currentCenter, targetCenter, timeElpased / _crouchAnimationTime);
            _groundCheck.localPosition = Vector3.Lerp(currentGroundCheckPosition, targetGoundCheckPosition, timeElpased / _crouchAnimationTime);
            float posY = Mathf.Lerp(currentPositionY, targetPositionY, timeElpased / _crouchAnimationTime);
            transform.position = new Vector3(transform.position.x, posY, transform.position.z);

            //this is intentionally regular delta time to prevent animation when game is paused
            timeElpased += CappedDeltaTime;
            yield return null;
        }

        _characterController.height = targetHeight;
        _characterController.center = targetCenter;
        _groundCheck.localPosition = targetGoundCheckPosition;
        transform.position = new Vector3(transform.position.x, targetPositionY, transform.position.z);

        _standUpCoroutine = null;
    }

    private bool CanStandUp()
    {
        //starts from camera but we need to start from top so +offset
        float castDistance = _cameraTopOffset;
        //radius is inside of the sphereCast so we don't need it here
        castDistance -= _characterController.radius;
        //+height that is requierd to stand up
        castDistance += _standHeight - _characterController.height;

        RaycastHit[] hits = Physics.SphereCastAll(_playerCamera.position, _characterController.radius, Vector3.up, castDistance);

        int length = 0;

        foreach (RaycastHit hit in hits)
        {
            if (!hit.collider.isTrigger) length++;
        }

        if (length > 1)
        {
            return false;
        }

        return true;
    }

    private void StartCrouchAudio(EventReference eventRef)
    {
        if (_crouchAudioInstance.isValid())
        {
            _crouchAudioInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        }
        _crouchAudioInstance = RuntimeManager.CreateInstance(eventRef);
        _crouchAudioInstance.start();
    }

    private IEnumerator AnimateCameraHeight()
    {
        float highCameraPosY = 1.4f;

        float targetCameraPosY;
        float tweenSpeed;

        if (_cameraIsUp)
        {
            targetCameraPosY = _baseCameraPosY;
            tweenSpeed = 0.4f;
        }
        else
        {
            targetCameraPosY = highCameraPosY;
            tweenSpeed = 0.15f;
        }

        Tween moveCameraTween = _playerCamera.DOLocalMoveY(targetCameraPosY, tweenSpeed);
        moveCameraTween.SetSpeedBased().SetEase(Ease.InOutSine);

        while (moveCameraTween.IsActive()) yield return null;
        if (_cameraIsUp) 
        {
            RuntimeManager.PlayOneShot(FmodEvents.Instance.PlayerFootsteps);
            yield return new WaitForSeconds(0.25f);
        }

        _cameraIsUp = !_cameraIsUp;
        //if (!_cameraIsUp) RuntimeManager.PlayOneShot(FmodEvents.Instance.H_PlayerFootsteps);
        //else RuntimeManager.PlayOneShot(FmodEvents.Instance.H_PlayerCruchesHit);

        //_moveCameraCoroutine = null;
    }

    private void ToggleDebugSprint(InputAction.CallbackContext context)
    {
        _isDebugSprintActive = !_isDebugSprintActive;
    }

    private void ToggleDebugNoClip(InputAction.CallbackContext context)
    {
        _isDebugNoClipActive = !_isDebugNoClipActive;
        _characterController.enabled = !_isDebugNoClipActive;
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (SceneViewGizmoSettings.DrawPlayer)
        {
            DrawStandingHeightOnCrouch();
            DrawCharacterController();
        }
    }

    private void DrawStandingHeightOnCrouch()
    {
        if (_isCrouching)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawRay(_playerCamera.position, Vector3.up * (_cameraTopOffset + _standHeight - _characterController.height));
        }
    }

    private void DrawCharacterController()
    {
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;

        Vector3 center = _characterController.center;
        float height = _characterController.height;
        float radius = _characterController.radius;

        Vector3 topSphereCenter = center;
        Vector3 bottomSphereCenter = center;

        topSphereCenter.y += (height / 2) - radius;
        bottomSphereCenter.y -= (height / 2) - radius;

        Gizmos.DrawWireSphere(topSphereCenter, radius);
        Gizmos.DrawWireSphere(bottomSphereCenter, radius);

        Gizmos.DrawLine(topSphereCenter + Vector3.forward * radius, bottomSphereCenter + Vector3.forward * radius);
        Gizmos.DrawLine(topSphereCenter - Vector3.forward * radius, bottomSphereCenter - Vector3.forward * radius);
        Gizmos.DrawLine(topSphereCenter + Vector3.right * radius, bottomSphereCenter + Vector3.right * radius);
        Gizmos.DrawLine(topSphereCenter - Vector3.right * radius, bottomSphereCenter - Vector3.right * radius);
    }
#endif
}