using UnityEngine;

namespace WitchGame.GhostAI
{
    public class GhostAttackState : IGhostState
    {
        private readonly GhostController controller;
        private float attackTimer;

        public GhostAttackState(GhostController controller)
        {
            this.controller = controller;
        }

        public void Enter()
        {
            attackTimer = 0f;
        }

        public void Update()
        {
            if (!controller.HasValidPlayerTarget())
            {
                EndAttackAndReturnToRoam();
                return;
            }

            attackTimer += Time.deltaTime;
            Vector3 playerPosition = controller.PlayerTransform.position;

            controller.MoveTowards(playerPosition, controller.AttackSpeed);
            controller.RotateTowards(playerPosition);

            bool reachedTarget = Vector3.Distance(controller.transform.position, playerPosition) <= controller.AttackReachDistance;
            bool attackTimedOut = attackTimer >= controller.MaxAttackDuration;

            if (reachedTarget)
            {
                controller.TryDealDamageToPlayer();
                EndAttackAndReturnToRoam();
                return;
            }

            if (attackTimedOut)
            {
                EndAttackAndReturnToRoam();
            }
        }

        public void Exit()
        {
        }

        private void EndAttackAndReturnToRoam()
        {
            controller.TriggerAttackCooldown();
            controller.ChangeState(GhostStateType.Roam);
        }
    }
}
