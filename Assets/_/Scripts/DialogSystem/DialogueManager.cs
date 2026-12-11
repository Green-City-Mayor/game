using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DialogueSystem
{

    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager instance;

        [SerializeField] private int currentTextIndex = 0;
        [SerializeField] private int unlockedIndex = 0;
        [SerializeField] private List<string> textList = new();
        [SerializeField] private DialogBox dialogueBox;

        //UI
        [SerializeField] private Button nextButton;
        [SerializeField] private Button prevButton;
        [SerializeField] private Transform continueIndicator;

        public UnityAction dialogueCompleteEvent;
        public int CurrentIndex => currentTextIndex;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else
            {
                Destroy(this);
                return;
            }
            Assert.IsNotNull(dialogueBox);
            HideDialogue();
            Debug.Log("Dialogue System Init");
        }

        public void Init(string text)
        {
            ResetDialogue();
            textList.Add(text);
            UpdateUI();
        }

        public void Init(List<string> textSquence, int unlocked = 0)
        {
            ResetDialogue();
            unlockedIndex = unlocked;
            textList.AddRange(textSquence);
            UpdateUI();
        }
        public void AppendText(string text, int unlocked = 0)
        {
            unlockedIndex = textList.Count;
            textList.Add(text);
            UpdateUI();
        }
        public void AppendText(List<string> textSequence, int unlocked = 0)
        {
            unlockedIndex = textList.Count + unlocked;
            textList.AddRange(textSequence);
            UpdateUI();
        }
        public void UnlockAndShow()
        {
            if (unlockedIndex < textList.Count - 1)
            {
                unlockedIndex++;
                currentTextIndex = unlockedIndex;
                UpdateUI();
            }
            else
            {
                dialogueCompleteEvent.Invoke();
            }
        }
        public void Prev()
        {
            if (currentTextIndex > 0)
            {
                currentTextIndex--;
                UpdateUI();
            }
        }
        public void UnlockNext()
        {
            unlockedIndex = Mathf.Max(unlockedIndex + 1, textList.Count - 1);
            nextButton.interactable = currentTextIndex < unlockedIndex;
            UpdateUI();
        }
        public void TryNext()
        {
            if (currentTextIndex < unlockedIndex && unlockedIndex < textList.Count)
            {
                currentTextIndex++;
                UpdateUI();
            }
            else if (unlockedIndex >= textList.Count - 1)
            {
                dialogueCompleteEvent?.Invoke();
            }
        }
        public void UpdateUI()
        {
            prevButton.interactable = currentTextIndex > 0;
            nextButton.interactable = currentTextIndex < unlockedIndex;
            continueIndicator.gameObject.SetActive(currentTextIndex < unlockedIndex);
            RenderDialogue();
        }
        private void RenderDialogue()
        {
            if (0 < textList.Count && currentTextIndex < textList.Count)
            {
                dialogueBox.SetDialogue(textList[currentTextIndex]);
            }
        }
        public void HideDialogue()
        {
            dialogueBox.HideBox();
        }


        private void ResetDialogue()
        {
            textList.Clear();
            currentTextIndex = 0;
            unlockedIndex = 0;
            dialogueBox.Clear();
            nextButton.interactable = false;
            prevButton.interactable = false;
            continueIndicator.gameObject.SetActive(false);
        }
    }
}
