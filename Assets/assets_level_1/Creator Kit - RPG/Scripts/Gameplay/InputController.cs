using UnityEngine;

namespace RPGM.UI
{
    public class InputController : MonoBehaviour
    {
        public enum State
        {
            CharacterControl,
            DialogControl,
            Pause
        }

        State state;

        public void ChangeState(State state)
        {
            this.state = state;
        }

        void Update()
        {

        }
    }
}