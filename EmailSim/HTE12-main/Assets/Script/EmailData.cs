// EmailData.cs
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class EmailData
{
    public string receiver;
    public string subject;
    public string content;
    public string sender;
    public string date;
    public int id;
    public bool isRead;
}

[Serializable]
public class EmailListWrapper
{
    public List<EmailData> list;
}