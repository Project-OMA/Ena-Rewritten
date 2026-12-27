using System.Collections.Generic;
using UnityEngine;
using System.IO;
using UnityEngine.XR;
using System.Linq;

public class LeftHand : MonoBehaviour
{

    public HandFeedback handFeedback;
    
    public ControllerDetector controllerDetector;

    //para o objectiveManager (verificando os objetos q o usuario tem interacao):
    private ObjectiveManager objectiveManager;

    public static bool leftInside = false;

    public static bool reducedLeft = false;


    void Start()
    {

        controllerDetector = FindObjectOfType<ControllerDetector>();
        objectiveManager = FindObjectOfType<ObjectiveManager>();
        
    }
    
    private void OnCollisionEnter(Collision collision)
    {
        CheckGoalContact(collision.collider);

        if (handFeedback != null && !HandCheck.LeftHand &&
            handFeedback.LocateCollidedObjectRoot(collision.gameObject) != null)
        {
            HandCheck.LeftHand = true;
            handFeedback.HandleCollisionEnter(collision, "Left"); 
        }
        

    }
    
    private void OnCollisionStay(Collision collision)
    {
        CheckGoalContact(collision.collider);
        ControllerDetector.frameCounterLeft++;

        if (handFeedback != null && controllerDetector != null && ControllerDetector.frameCounterLeft % 2 == 0 && HandFeedback.innerFeedbackLeft && !leftInside)
        {
            HandFeedback.outLeft = false;
            handFeedback.DetectControllerLeft();
            controllerDetector.HandVariationLeft();
            
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        CheckGoalContact(other);
    }

    private void OnTriggerStay(Collider other)
    {
        CheckGoalContact(other);
    }

    private void CheckGoalContact(Collider other)
    {
        if (other == null || other.CompareTag("Final"))
            return;
        if (objectiveManager == null)
            objectiveManager = FindObjectOfType<ObjectiveManager>();
        if (objectiveManager != null)
            objectiveManager.CheckGoalTouch(other.gameObject);
    }

    private void OnCollisionExit(Collision collision)
    {
        if (handFeedback == null)
            return;

        HandFeedback.outLeft = true;
        handFeedback.DetectControllerLeft();
        ControllerDetector.canAlternateLeft = false;
        ControllerDetector.frameCounterLeft = 0;
        Debug.Log("LEFTaaaaaa");
        handFeedback.HandleCollisionExit(collision, "Left");

    }

    


    
}
