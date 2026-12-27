using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ObjectiveManager : MonoBehaviour
{
    private List<GameObject> goals;
    private GameObject player;
    private GameObject nextGoal;
    [SerializeField] private TMP_Text goalText;
    private bool completed = false;
    [SerializeField] private AudioSource objectiveVoice;
    private AudioSource goalLocationAudio;
    [SerializeField] private AudioSource successAudio;

    // pra liberar a chegada
    public bool CanReachFinalGoal
    {
        get
        {
            if (goals == null)
                return false;

            foreach (GameObject goal in goals)
            {
                if (goal != null && !IsFinalGoal(goal))
                    return false;
            }

            return true;
        }
    }

    private bool IsFinalGoal(GameObject goal)
    {
        return goal.CompareTag("Final") ||
            goal.GetComponentInChildren<FlagScript>(true) != null;
    }


    IEnumerator Start()
    {
        MapBuilder mapBuilder = GetComponent<MapBuilder>();
        goals = new List<GameObject>(mapBuilder.SpawnedGoals);
        player = mapBuilder.playerReference;
        foreach (TMP_Text text in player.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.gameObject.name == "TextGoals")
            {
                goalText = text;
                break;
            }
        }
        yield return null;

        VoiceManager voiceManager = FindObjectOfType<VoiceManager>();
        if (voiceManager != null)
        {
            yield return new WaitUntil(() => voiceManager == null || voiceManager.IntroFinished);
        }

        FindClosestGoal();


    }

    // Update is called once per frame
    void Update()
    {
        if (completed)
        {
            GoalAchieved();
            completed = false;
        }
    }

    void FindClosestGoal(){
        StopGoalLocationAudio();
        Debug.Log("Objetivos restantes: " + goals.Count);
        float lessDistance = float.MaxValue;
        nextGoal = null;
        Vector3 playerPosition = player.transform.position;
        bool includeFinalGoal = CanReachFinalGoal;

        foreach (GameObject goal in goals){
             if (goal == null || (!includeFinalGoal && IsFinalGoal(goal)))
                 continue;

             Vector3 goalPosition = goal.transform.position;
             float distance = Vector3.Distance(playerPosition,goalPosition);
             if(distance<lessDistance){
                lessDistance = distance;
                nextGoal = goal;
             }
        }
        if (nextGoal == null)
            {
                if (objectiveVoice != null)
                    objectiveVoice.Stop();
                goalText.text = "Todos os objetivos encontrados!";
                return;
            }
        string goalName = nextGoal.name.Split(':')[0];
        goalText.text = "Encontre " + goalName;
        if (objectiveVoice != null)
            objectiveVoice.Stop();

// SOMMMM
        ObjectFeedbackSettings feedback =
            nextGoal.GetComponent<ObjectFeedbackSettings>();

        if (objectiveVoice != null && feedback != null &&
            feedback.settings != null &&
            feedback.settings.objectiveAudio != null)
        {
            objectiveVoice.clip = feedback.settings.objectiveAudio;
            objectiveVoice.Play();
        }

        PlayGoalLocationAudio(feedback);
    }

    private void PlayGoalLocationAudio(ObjectFeedbackSettings feedback)
    {
        if (feedback == null || feedback.settings == null || feedback.settings.sound2 == null)
            return;

        // simplificar curva de som
        if (goalLocationAudio == null)
        {
            GameObject soundObject = new GameObject("GoalLocationAudio");
            goalLocationAudio = soundObject.AddComponent<AudioSource>();
            goalLocationAudio.playOnAwake = false;
            goalLocationAudio.loop = true;
            goalLocationAudio.spatialBlend = 1f;
            goalLocationAudio.spread = 0f;
            goalLocationAudio.dopplerLevel = 0f;
            goalLocationAudio.rolloffMode = AudioRolloffMode.Custom;
            goalLocationAudio.minDistance = 1f;
            goalLocationAudio.maxDistance = 50f;
            AnimationCurve volumeByDistance = AnimationCurve.Linear(0f, 1f, 1f, 0.005f);
            volumeByDistance.AddKey(new Keyframe(1f / 50f, 1f, 0f, 0f));
            volumeByDistance.AddKey(new Keyframe(4f / 50f, 0.2f, 0f, 0f));
            volumeByDistance.AddKey(new Keyframe(8f / 50f, 0.03f, 0f, 0f));
            goalLocationAudio.SetCustomCurve(AudioSourceCurveType.CustomRolloff, volumeByDistance);
        }
        goalLocationAudio.transform.SetParent(nextGoal.transform, false);
        goalLocationAudio.transform.localPosition = Vector3.zero;
        goalLocationAudio.clip = feedback.settings.sound2;
        goalLocationAudio.Play();
    }

    private void StopGoalLocationAudio()
    {
        if (goalLocationAudio == null)
            return;

        goalLocationAudio.Stop();
        goalLocationAudio.clip = null;
    }

    private void OnDisable()
    {
        StopGoalLocationAudio();
    }

    private void OnDestroy()
    {
        if (goalLocationAudio != null)
            Destroy(goalLocationAudio.gameObject);
    }

    void GoalAchieved(){
        Debug.Log("Objetivo concluido: " + nextGoal.name, nextGoal);
        goals.Remove(nextGoal);
        FindClosestGoal();
    }

    public void CheckGoalTouch(GameObject touchedObject){
    if (touchedObject == null || nextGoal == null || completed)
        return;

    if (touchedObject == nextGoal ||
        touchedObject.transform.IsChildOf(nextGoal.transform))
    {
        completed = true;
        successAudio.Play();
    }
}
            
}
