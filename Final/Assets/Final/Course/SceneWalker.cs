// SceneWalker.cs — 공용 최소 1인칭 걷기 (S13~)
// 씬: S13_Pavilion_Finish / 오브젝트: Player
// WASD 이동, 마우스로 둘러보기, Shift 달리기, Space 점프
// 클릭하면 마우스가 화면에 고정되고, Esc로 풀림
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class SceneWalker : MonoBehaviour
{
    public Transform cameraTransform;      // 자식으로 둔 카메라 (눈높이)
    public float moveSpeed = 2.5f;         // 걷는 속도 (초당 m)
    public float runMultiplier = 2f;       // Shift를 누르면 곱해지는 배율
    public float lookSensitivity = 0.1f;   // 마우스 감도
    public float gravity = -9.8f;
    public float jumpHeight = 0.9f;        // Space로 뛰어오르는 높이 (m)

    CharacterController controller;
    float pitch;          // 위아래로 고개를 든 각도
    float verticalSpeed;  // 떨어지는 속도
    bool guidedTour;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    void Update()
    {
        if (guidedTour) return;
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // 마우스 고정: 클릭하면 고정, Esc로 해제
        if (mouse.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
        if (kb.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;

        // 둘러보기: 좌우는 몸 전체, 위아래는 카메라만
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = mouse.delta.ReadValue() * lookSensitivity;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
            if (cameraTransform != null) cameraTransform.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        // 이동: 바라보는 방향 기준 앞뒤, 좌우
        Vector3 input = Vector3.zero;
        if (kb.wKey.isPressed) input.z += 1f;
        if (kb.sKey.isPressed) input.z -= 1f;
        if (kb.dKey.isPressed) input.x += 1f;
        if (kb.aKey.isPressed) input.x -= 1f;

        if (kb.upArrowKey.isPressed) input.z += 1f;
        if (kb.downArrowKey.isPressed) input.z -= 1f;
        if (kb.rightArrowKey.isPressed) input.x += 1f;
        if (kb.leftArrowKey.isPressed) input.x -= 1f;

        float speed = moveSpeed * (kb.shiftKey.isPressed ? runMultiplier : 1f);
        Vector3 move = transform.TransformDirection(input.normalized) * speed;

        // 중력: 땅에 닿아 있으면 살짝 눌러 두고, 아니면 떨어짐
        if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
        if (kb.spaceKey.wasPressedThisFrame) Jump();
        float v0 = verticalSpeed;
        verticalSpeed += gravity * Time.deltaTime;
        move.y = 0.5f * (v0 + verticalSpeed);   // 평균 속도: 프레임 길이와 상관없이 점프 높이가 jumpHeight로 정확

        controller.Move(move * Time.deltaTime);
    }

    // 점프: 땅에 서 있을 때만, jumpHeight까지 올라가는 처음 속도 v = sqrt(2 g h)
    public void Jump()
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller.isGrounded) verticalSpeed = Mathf.Sqrt(2f * jumpHeight * -gravity);
    }

    // The recorded tour moves the same CharacterController used for manual walking.
    public void BeginGuidedTour(Vector3 cameraStart)
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        if (cameraTransform == null) cameraTransform = GetComponentInChildren<Camera>().transform;
        guidedTour = true;
        controller.enabled = false;
        transform.position = cameraStart - cameraTransform.localPosition;
        controller.enabled = true;
        Cursor.lockState = CursorLockMode.None;
    }

    public void MoveGuidedTour(Vector3 cameraDestination, Vector3 lookAt)
    {
        Vector3 walkerDestination = cameraDestination - cameraTransform.localPosition;
        controller.Move(walkerDestination - transform.position);
        cameraTransform.rotation = Quaternion.LookRotation(lookAt - cameraTransform.position, Vector3.up);
    }
}
