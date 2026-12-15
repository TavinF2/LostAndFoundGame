using UnityEngine;

[CreateAssetMenu(
    fileName = "LostAndFoundDatabase",
    menuName = "Lost And Found/Database")]
public class LostAndFoundDatabase : ScriptableObject
{
    [Header("Shelf Items")]
    public ItemData[] items;

    [Header("Customers")]
    public CustomerData[] customers;
}