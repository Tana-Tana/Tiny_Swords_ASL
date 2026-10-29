using UnityEngine;

// Mỗi bản sao bắt đầu anim ở thời điểm ngẫu nhiên và chạy nhanh/chậm hơn chút, để không đung đưa đồng loạt
[RequireComponent(typeof(Animator))]
public class RandomAnimStart : MonoBehaviour
{
    [SerializeField] private string startState;   // để trống = state mặc định của controller
    [SerializeField] private Vector2 speedRange = new(0.9f, 1.1f);

    private void Start()
    {
        var animator = GetComponent<Animator>();
        if (!animator.runtimeAnimatorController) return;

        var hash = string.IsNullOrEmpty(startState)
            ? animator.GetCurrentAnimatorStateInfo(0).fullPathHash
            : Animator.StringToHash(startState);
        animator.Play(hash, 0, Random.value);
        animator.speed = Random.Range(speedRange.x, speedRange.y);
    }
}
