using System.Collections;
using SecondLife.Managers;
using SecondLife.Rooms;
using UnityEngine;

namespace SecondLife.Levels
{
    /// <summary>
    /// Base class for every repair mini-game.
    ///
    /// To make a real puzzle:
    ///   1. Create a script that inherits LevelBase.
    ///   2. Put your setup in OnLevelStarted() (Room, Index and ObjectData are already filled in).
    ///   3. Call CompleteLevel() when the player wins, or AbortLevel() to leave without finishing.
    ///   4. Make a scene for it, add the scene to the build list and type its name into the
    ///      object's "Level Scene Name" field in the room's RoomData asset.
    /// Reporting to ProgressManager and returning to the room is handled here, so it never changes.
    /// </summary>
    public abstract class LevelBase : MonoBehaviour
    {
        [Header("Only used when you press Play directly in this scene")]
        [SerializeField] private RoomId testRoom = RoomId.LivingRoom;
        [SerializeField] private int testObjectIndex = 0;

        [Header("Completion")]
        [Tooltip("Seconds to show the restored object before returning to the room.")]
        [SerializeField] private float returnDelay = 2.2f;

        protected RoomId Room { get; private set; }
        protected int Index { get; private set; }
        /// <summary>Name + broken/restored sprites of the object being repaired (may be null in test mode).</summary>
        protected RoomObjectData ObjectData { get; private set; }
        protected string ReturnScene { get; private set; }
        protected bool IsFinished { get; private set; }

        protected virtual void Start()
        {
            if (LevelContext.HasLevel)
            {
                Room = LevelContext.Room;
                Index = LevelContext.Index;
                ObjectData = LevelContext.ObjectData;
                ReturnScene = LevelContext.ReturnScene;
            }
            else
            {
                // Scene was played on its own: use the test values from the Inspector.
                Room = testRoom;
                Index = testObjectIndex;
                RoomData room = ProgressManager.Instance != null ? ProgressManager.Instance.GetRoomData(testRoom) : null;
                ObjectData = room != null && testObjectIndex >= 0 && testObjectIndex < room.objects.Count ? room.objects[testObjectIndex] : null;
                ReturnScene = room != null ? room.sceneName : SceneNames.Corridor;
            }

            OnLevelStarted();
        }

        /// <summary>Set up the puzzle here.</summary>
        protected abstract void OnLevelStarted();

        /// <summary>Optional: react to winning (e.g. show the restored sprite) before returning.</summary>
        protected virtual void OnLevelCompleted() { }

        /// <summary>Call when the player solves the puzzle. Saves progress and returns to the room.</summary>
        protected void CompleteLevel()
        {
            if (IsFinished) return;
            IsFinished = true;

            if (ProgressManager.Instance != null)
                ProgressManager.Instance.CompleteLevel(Room, Index);

            OnLevelCompleted();
            StartCoroutine(ReturnAfterDelay(returnDelay));
        }

        /// <summary>Leave the level without completing it.</summary>
        public void AbortLevel()
        {
            if (IsFinished) return;
            IsFinished = true;
            ReturnToRoom();
        }

        private IEnumerator ReturnAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            ReturnToRoom();
        }

        private void ReturnToRoom()
        {
            string target = SceneLoader.CanLoad(ReturnScene) ? ReturnScene : SceneNames.Corridor;
            LevelContext.Clear();
            SceneLoader.Load(target);
        }
    }
}
