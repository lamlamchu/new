using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TabController : MonoBehaviour
{
    public GameObject windowCanvas;
    public Image[] tabImages;
    public GameObject[] pages;

    private int currentTab = 0;
    private bool[] pageStates; 

    void Start()
    {

        pageStates = new bool[pages.Length];


        if (windowCanvas != null)
        {
            windowCanvas.SetActive(false);
        }

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null)
            {
                pages[i].SetActive(false);
                pageStates[i] = false;
            }
        }
    }

    public void ActivateTab(int tabNo)
    {
        if (tabNo < 0 || tabNo >= pages.Length || tabNo >= tabImages.Length)
            return;

        // Make sure window is active
        if (windowCanvas != null && !windowCanvas.activeSelf)
            windowCanvas.SetActive(true);

        // Check if clicking the same tab
        if (currentTab == tabNo && pageStates[tabNo])
        {
            // Close only this  page
            if (pages[tabNo] != null)
            {
                pages[tabNo].SetActive(false);
                pageStates[tabNo] = false;
                windowCanvas.SetActive(false);

                UpdateTabAppearance(tabNo, false);
            }
        }
        else
        {

            if (pages[tabNo] != null)
            {
                pages[tabNo].SetActive(true);
                pageStates[tabNo] = true;

                UpdateTabAppearance(tabNo, true);
            }

            currentTab = tabNo;
        }
    }

    public void ClosePage(int pageIndex)
    {
        if (pageIndex >= 0 && pageIndex < pages.Length && pages[pageIndex] != null)
        {
            pages[pageIndex].SetActive(false);
            pageStates[pageIndex] = false;
            UpdateTabAppearance(pageIndex, false);
        }
    }

    public void OpenPage(int pageIndex)
    {
        if (pageIndex >= 0 && pageIndex < pages.Length && pages[pageIndex] != null)
        {
            pages[pageIndex].SetActive(true);
            pageStates[pageIndex] = true;
            UpdateTabAppearance(pageIndex, true);
            currentTab = pageIndex;
        }
    }

    public void CloseWindow()
    {
        if (windowCanvas != null)
        {

            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] != null)
                {
                    pages[i].SetActive(false);
                    pageStates[i] = false;
                    windowCanvas.SetActive(false);
                    UpdateTabAppearance(i, false);
                }
            }

            windowCanvas.SetActive(false);
        }
    }

    public void OpenWindow()
    {
        if (windowCanvas != null)
        {
            windowCanvas.SetActive(true);

        }
    }

    public void OnTabButtonClick(int tabIndex)
    {
        ActivateTab(tabIndex);
    }

    private void UpdateTabAppearance(int tabIndex, bool isActive)
    {
        if (tabImages != null && tabIndex < tabImages.Length && tabImages[tabIndex] != null)
        {

            Color tabColor = tabImages[tabIndex].color;
            tabColor.a = isActive ? 1f : 0.5f; 
            tabImages[tabIndex].color = tabColor;

        }
    }

    public int GetOpenPagesCount()
    {
        int count = 0;
        foreach (bool state in pageStates)
        {
            if (state) count++;
        }
        return count;
    }


    public void CloseAllPagesExcept(int exceptIndex)
    {
        for (int i = 0; i < pages.Length; i++)
        {
            if (i != exceptIndex && pages[i] != null)
            {
                pages[i].SetActive(false);
                pageStates[i] = false;
                windowCanvas.SetActive(false);
                UpdateTabAppearance(i, false);
            }
        }
    }


    
}
