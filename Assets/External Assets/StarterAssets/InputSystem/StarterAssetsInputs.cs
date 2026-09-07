using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	public class StarterAssetsInputs : MonoBehaviour
	{
		[Header("Character Input Values")]
		public Vector2 move;
		public Vector2 look;
		public bool jump;
		public bool sprint;

		[Header("Movement Settings")]
		public bool analogMovement;

		[Header("Mouse Cursor Settings")]
		public bool cursorLocked = true;
		public bool cursorInputForLook = true;

		[Header("Game State Reference (Optional)")]
		[SerializeField] private WitchHealth witchHealth;

		private bool isGameEnded = false;

		public bool IsCursorLocked => cursorLocked;


		private void Start()
		{
			SetCursorState(cursorLocked);
		}

		private void OnEnable()
		{
			SubscribeEvents();
		}

		private void OnDisable()
		{
			UnsubscribeEvents();
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			if (IsGameEnded())
			{
				SetCursorState(false);
				return;
			}

			SetCursorState(hasFocus && cursorLocked);
		}

#if ENABLE_INPUT_SYSTEM
		public void OnMove(InputValue value)
		{
			MoveInput(value.Get<Vector2>());
		}

		public void OnLook(InputValue value)
		{
			if (cursorInputForLook)
			{
				LookInput(value.Get<Vector2>());
			}
		}

		public void OnJump(InputValue value)
		{
			JumpInput(value.isPressed);
		}

		public void OnSprint(InputValue value)
		{
			SprintInput(value.isPressed);
		}
#endif

		public void MoveInput(Vector2 newMoveDirection)
		{
			move = newMoveDirection;
		}

		public void LookInput(Vector2 newLookDirection)
		{
			look = newLookDirection;
		}

		public void JumpInput(bool newJumpState)
		{
			jump = newJumpState;
		}

		public void SprintInput(bool newSprintState)
		{
			sprint = newSprintState;
		}

		public void SetCursorState(bool newState)
		{
			Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
			Cursor.visible = !newState;
		}

		public void SetCursorLocked(bool locked)
		{
			cursorLocked = locked;
			cursorInputForLook = locked;
			SetCursorState(locked);
		}

		private void SubscribeEvents()
		{
			if (witchHealth == null)
			{
				return;
			}

			witchHealth.OnWitchDeath -= HandleWitchDeath;
			witchHealth.OnWitchDeath += HandleWitchDeath;
		}

		private void UnsubscribeEvents()
		{
			if (witchHealth != null)
			{
				witchHealth.OnWitchDeath -= HandleWitchDeath;
			}
		}

		private void HandleWitchDeath()
		{
			isGameEnded = true;
			SetCursorLocked(false);
		}

		private bool IsGameEnded()
		{
			if (isGameEnded)
			{
				return true;
			}

			if (witchHealth != null && witchHealth.IsDead)
			{
				isGameEnded = true;
				return true;
			}

			return !cursorLocked;
		}
	}

}