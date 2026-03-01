using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AppController : MonoBehaviour
{
    
    public GameObject windowCanvas;
    public Image[] tabImages;
    public GameObject[] pages;

    void Start()
    {
            windowCanvas.SetActive(false);
}

    public void ActivateTab(int tabNo)
    {
        windowCanvas.SetActive(true);
        for (int i = 0; i< pages.Length; i++)
        {
            pages[i].SetActive(false);
            tabImages[i].color = Color.gray; // Inactive color
        }
        pages[tabNo].SetActive(true);
        tabImages[tabNo].color = Color.white; // Active color
    }  
}