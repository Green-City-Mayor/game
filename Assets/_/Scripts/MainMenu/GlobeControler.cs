using System.Collections;
using System.Collections.Generic;
using System.Threading;
using TaxSystem;
using UnityEngine;

public class GlobeControler : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 rotationDir = Vector3.zero;
    [SerializeField] private float rotationSpeed = 1.0f;
    [SerializeField] List<Vector3> setRotations = new List<Vector3>();
    
    private int currentRotation = 0;
    void Start()
    {        
        StartRotation();
    }    

    public void StartRotation()
    {

        StartCoroutine(Rotate());
    }

    public void StopRotation()
    {
        StopAllCoroutines();
    }
    public void SetRotation(int index, float speed = 1f)
    {
        currentRotation = index;
        StartCoroutine(RotateTo(Quaternion.Euler(setRotations[currentRotation]), speed));
    }
    public void NextRotation()
    {
        currentRotation += 1;
        currentRotation = (currentRotation % setRotations.Count + setRotations.Count) % setRotations.Count;
        SetRotation(currentRotation);
    }
    public void PreviousRotation()
    {
        currentRotation -= 1;
        currentRotation = (currentRotation % setRotations.Count + setRotations.Count) % setRotations.Count;
        SetRotation(currentRotation);
    }
    private IEnumerator RotateTo(Quaternion targetAngle, float speed)
    {

        float timeCount = 0f;
        Quaternion startRotation = target.rotation;
        while (timeCount * speed < 1f)
        {
            //Debug.Log($"{target.eulerAngles} -> {targetAngle.eulerAngles} | {timeCount} | {speed}");
            target.rotation = Quaternion.Slerp(startRotation, targetAngle, timeCount * speed);
            timeCount = timeCount + Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator Rotate()
    {
        while (true)
        {
            target.RotateAround(target.position, rotationDir, rotationSpeed * Time.deltaTime);
            yield return null;
        }
    }

}
