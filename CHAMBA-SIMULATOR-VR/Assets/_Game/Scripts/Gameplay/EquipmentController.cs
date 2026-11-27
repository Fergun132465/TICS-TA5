using UnityEngine;

public class EquipmentController : MonoBehaviour
{
    [SerializeField] private Transform holdPoint;
    [SerializeField] private Transform shovelRestPoint;
    [SerializeField] private Transform bucketSpawnPoint;
    [SerializeField] private GameObject shovelObject;
    [SerializeField] private GameObject bucketObject;
    [SerializeField] private GameObject filledConcreteVisual;
    [SerializeField] private Vector3 shovelLocalPosition = new Vector3(0.42f, -0.35f, 0.65f);
    [SerializeField] private Vector3 shovelLocalRotation = new Vector3(10f, 0f, 12f);
    [SerializeField] private Vector3 bucketLocalPosition = new Vector3(0.38f, -0.32f, 0.62f);
    [SerializeField] private Vector3 bucketLocalRotation = new Vector3(-8f, 0f, 0f);

    public GameObject ShovelObject => shovelObject;
    public GameObject BucketObject => bucketObject;

    public bool EquipShovel()
    {
        if (shovelObject == null || holdPoint == null) return false;
        SetColliders(shovelObject, false);
        shovelObject.transform.SetParent(holdPoint, false);
        shovelObject.transform.localPosition = shovelLocalPosition;
        shovelObject.transform.localRotation = Quaternion.Euler(shovelLocalRotation);
        shovelObject.SetActive(true);
        return true;
    }

    public bool EquipBucket()
    {
        if (bucketObject == null || holdPoint == null) return false;
        SetColliders(bucketObject, false);
        bucketObject.transform.SetParent(holdPoint, false);
        bucketObject.transform.localPosition = bucketLocalPosition;
        bucketObject.transform.localRotation = Quaternion.Euler(bucketLocalRotation);
        bucketObject.SetActive(true);
        SetBucketFull(false);
        return true;
    }

    public void RestShovel()
    {
        if (shovelObject == null || shovelRestPoint == null) return;
        shovelObject.transform.SetParent(shovelRestPoint, false);
        shovelObject.transform.localPosition = Vector3.zero;
        shovelObject.transform.localRotation = Quaternion.identity;
        SetColliders(shovelObject, true);
        shovelObject.SetActive(true);
    }

    public void ResetBucketAtSpawn()
    {
        if (bucketObject == null || bucketSpawnPoint == null) return;
        SetBucketFull(false);
        bucketObject.transform.SetParent(bucketSpawnPoint, false);
        bucketObject.transform.localPosition = Vector3.zero;
        bucketObject.transform.localRotation = Quaternion.identity;
        SetColliders(bucketObject, true);
        bucketObject.SetActive(true);
    }

    public void SetBucketFull(bool full)
    {
        if (filledConcreteVisual != null) filledConcreteVisual.SetActive(full);
    }

    private static void SetColliders(GameObject root, bool enabled)
    {
        foreach (Collider col in root.GetComponentsInChildren<Collider>(true)) col.enabled = enabled;
    }
}
