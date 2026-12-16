using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System;

public class SortingManager : MonoBehaviour
{
    public enum WasteCategory
    {
        Plastic,
        Metal,
        General
    }

    [Serializable]
    public class SortingItem
    {
        public GameObject rubbishObject;
        public WasteCategory correctCategory;
    }

    [Header("Sorting Items")]
    public SortingItem[] sortingItems;

    [Header("UI")]
    public TMP_Text sortingProgress;
    public TMP_Text sortingFeedback;
    public Button plasticButton;
    public Button metalButton;
    public Button generalButton;

    private int currentItem = 0;
    private int score = 0;
    private bool answering = false;

    void Start()
    {
        plasticButton.onClick.AddListener(SortPlastic);
        metalButton.onClick.AddListener(SortMetal);
        generalButton.onClick.AddListener(SortGeneral);

        sortingFeedback.gameObject.SetActive(false);

        foreach (SortingItem item in sortingItems)
        {
            item.rubbishObject.SetActive(false);
        }
    }

    public void SortPlastic()
    {
        CheckAnswer(WasteCategory.Plastic);
    }

    public void SortMetal()
    {
        CheckAnswer(WasteCategory.Metal);
    }

    public void SortGeneral()
    {
        CheckAnswer(WasteCategory.General);
    }

    public void StartSorting()
    {
        currentItem = 0;
        score = 0;
        answering = false;

        ShowCurrentItem();
    }

    void ShowCurrentItem()
    {
        if (currentItem >= sortingItems.Length)
        {
            FinishSorting();
            return;
        }

        foreach (SortingItem item in sortingItems)
        {
            item.rubbishObject.SetActive(false);
        }

        sortingItems[currentItem].rubbishObject.SetActive(true);

        sortingProgress.text =
            "ITEM: " + (currentItem + 1) + " / " + sortingItems.Length +
            "     SCORE: " + score;

        sortingFeedback.gameObject.SetActive(false);
        answering = true;

        SetButtons(true);
    }

    void CheckAnswer(WasteCategory selectedCategory)
    {
        if (!answering)
            return;

        answering = false;

        if (selectedCategory == sortingItems[currentItem].correctCategory)
        {
            score += 5;
            sortingFeedback.text = "CORRECT! +5 POINTS";
        }
        else
        {
            score -= 5;
            sortingFeedback.text = "WRONG BIN! -5 POINTS";
        }

        sortingFeedback.gameObject.SetActive(true);
        SetButtons(false);

        StartCoroutine(NextItem());
    }

    IEnumerator NextItem()
    {
        yield return new WaitForSeconds(1.5f);

        currentItem++;
        ShowCurrentItem();
    }

    void FinishSorting()
    {
        foreach (SortingItem item in sortingItems)
        {
            item.rubbishObject.SetActive(false);
        }

        sortingProgress.text = "SORTING COMPLETED!";

        sortingFeedback.text =
            "FINAL SCORE: " + score + " / " +
            (sortingItems.Length * 5);

        sortingFeedback.gameObject.SetActive(true);

        SetButtons(false);
    }

    void SetButtons(bool state)
    {
        plasticButton.interactable = state;
        metalButton.interactable = state;
        generalButton.interactable = state;
    }
}
