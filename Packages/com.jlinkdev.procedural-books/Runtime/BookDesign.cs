using UnityEngine;

namespace JLink.Books
{
    [CreateAssetMenu(menuName = "JLink/Book Design")]
    public sealed class BookDesign : ScriptableObject
    {
        public BookRecipe recipe = new BookRecipe();
    }
}
