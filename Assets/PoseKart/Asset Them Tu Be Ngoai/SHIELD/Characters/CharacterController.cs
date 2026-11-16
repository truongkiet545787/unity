using UnityEngine;
using UnityEngine.InputSystem;

public class CharacterController : MonoBehaviour
{
    [SerializeField] private Shield _Shield;
    [SerializeField] private Animator _Anim;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            if (_Anim != null)
                _Anim.SetTrigger("Cast");
        }
    }

    // Gọi bằng Animation Event tại thời điểm nhân vật bung khiên.
    private void AnimationCallback_CastSpell()
    {
        if (_Shield != null)
            _Shield.OpenCloseShield();
    }
}