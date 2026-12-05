using Unity.Entities;
using UnityEngine;

public class Stadium : MonoBehaviour
{
    [SerializeField]
    GameObject ball;

    [SerializeField]
    GameObject goalPost;

    private static Stadium instance;

    private Stadium()
    {

    }

    public EResult Init()
    {
        EResult result = makeInstance();

        return EResult.SUCCESS;
    }

    private EResult makeInstance()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return EResult.FAILED;
        }

        instance = this;

        return EResult.SUCCESS;
    }

    public static Stadium GetInstance()
    {
        if (instance == null)
        {
            return null; 
        }
        return instance;
    }

    public GameObject GetBall()
    {
        return ball;
    }

    public GameObject GetGoalPost()
    {
        return goalPost;
    }
}
