using UnityEngine;

namespace WitchGame.GhostAI
{
    public class GhostRoamState : IGhostState
    {
        private readonly GhostController controller;
        private Vector3 currentWaypoint;
        private bool isWaitingAtWaypoint;
        private float waypointWaitTimer;
        private float attackCheckTimer;

        public GhostRoamState(GhostController controller)
        {
            this.controller = controller;
        }

        public void Enter()
        {
            isWaitingAtWaypoint = false;
            waypointWaitTimer = 0f;
            attackCheckTimer = 0f;
            currentWaypoint = controller.GetRandomPointInBounds();
        }

        public void Update()
        {
            CheckAttackAttempt();
            ProcessWaypointMovement();
        }

        public void Exit()
        {
        }

        private void CheckAttackAttempt()
        {
            if (controller.IsAttackOnCooldown || !controller.HasValidPlayerTarget())
            {
                return;
            }

            attackCheckTimer += Time.deltaTime;
            if (attackCheckTimer < controller.AttackCheckInterval)
            {
                return;
            }

            attackCheckTimer = 0f;
            if (Random.Range(0f, 100f) < controller.AttackChancePercentage)
            {
                controller.ChangeState(GhostStateType.Attack);
            }
        }

        private void ProcessWaypointMovement()
        {
            if (isWaitingAtWaypoint)
            {
                waypointWaitTimer += Time.deltaTime;
                if (waypointWaitTimer >= controller.WaypointWaitDuration)
                {
                    isWaitingAtWaypoint = false;
                    currentWaypoint = controller.GetRandomPointInBounds();
                }
                return;
            }

            controller.MoveTowards(currentWaypoint, controller.RoamSpeed);
            controller.RotateTowards(currentWaypoint);

            if (Vector3.Distance(controller.transform.position, currentWaypoint) <= controller.WaypointThreshold)
            {
                isWaitingAtWaypoint = true;
                waypointWaitTimer = 0f;
            }
        }
    }
}
