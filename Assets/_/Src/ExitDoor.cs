using System.Collections;
using UnityEngine;

public class ExitDoor : MonoBehaviour
{
    [SerializeField] private Transform closedLocation;
    [SerializeField] private Transform openLocation;
    [SerializeField] private float openDuration = 1.5f;

    private Coroutine moveRoutine;
    private bool isOpen;

    public bool IsOpen => isOpen;

    public void Open()
    {
        if (isOpen)
        {
            return;
        }

        isOpen = true;

        if (moveRoutine != null)
        {
            StopCoroutine(moveRoutine);
        }

        moveRoutine = StartCoroutine(MoveDoorRoutine(openLocation));
    }

    private IEnumerator MoveDoorRoutine(Transform target)
    {
        if (target == null)
        {
            yield break;
        }

        Vector3 startPosition = transform.localPosition;
        Vector3 targetPosition = target.localPosition;
        float timer = 0f;

        while (timer < openDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / openDuration);
            transform.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        transform.localPosition = targetPosition;
        moveRoutine = null;
    }

    private void Reset()
    {
        closedLocation = transform;
    }
}
