using UnityEngine;
using System.Collections.Generic;

public class ObjectFeedbackSettings : MonoBehaviour
{
    public FeedbackSettings settings;
}

public class FeedbackSettings
{
    public AudioClip sound1;
    public AudioClip sound2;
    public AudioClip sound3;
    public AudioClip objectiveAudio;
    public FeedbackTypeEnum[] feedbackTypes;
    public float hapticForce;

    public string materialtype;

    public List<float> hapticValues;
}
