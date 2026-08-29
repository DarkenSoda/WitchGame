using LitMotion;
using UnityEngine;

namespace WitchGame.GhostAI
{
    public class GhostSpawnState : IGhostState
    {
        private readonly GhostController controller;
        private MotionHandle spawnMotionHandle;

        public GhostSpawnState(GhostController controller)
        {
            this.controller = controller;
        }

        public void Enter()
        {
            Vector3 startPosition = controller.transform.position;
            Vector2 randomCircle = Random.insideUnitCircle * controller.SpawnOffsetRadius;
            Vector3 offset = controller.transform.right * randomCircle.x + controller.transform.up * randomCircle.y;
            Vector3 targetPosition = startPosition + (controller.transform.forward * controller.SpawnMoveDistance) + offset;

            spawnMotionHandle = LMotion.Create(startPosition, targetPosition, controller.SpawnDuration)
                .WithEase(Ease.OutQuad)
                .WithOnComplete(() => controller.ChangeState(GhostStateType.Roam))
                .Bind(position => controller.transform.position = position);
        }

        public void Update()
        {
        }

        public void Exit()
        {
            if (spawnMotionHandle.IsActive())
            {
                spawnMotionHandle.Cancel();
            }
        }
    }
}
