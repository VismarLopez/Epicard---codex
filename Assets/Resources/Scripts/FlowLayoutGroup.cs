using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("Layout/Flow Layout Group", 150)]
public class FlowLayoutGroup : LayoutGroup
{
    public float spacingX = 8f;
    public float spacingY = 8f;

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();
    }

    public override void SetLayoutHorizontal()
    {
        // La lógica horizontal se maneja de forma fluida en el paso vertical/posicionamiento
    }

    public override void SetLayoutVertical()
    {
        float width = rectTransform.rect.width;
        if (width <= 0) width = 100f; // Seguridad por si el contenedor carga con ancho 0

        float xPos = padding.left;
        float yPos = padding.top;
        float maxHeightInRow = 0f;

        for (int i = 0; i < rectChildren.Count; i++)
        {
            RectTransform child = rectChildren[i];

            float childWidth = LayoutUtility.GetPreferredSize(child, 0);
            float childHeight = LayoutUtility.GetPreferredSize(child, 1);

            if (childWidth <= 0) childWidth = child.rect.width;
            if (childHeight <= 0) childHeight = child.rect.height;

            // Si la ficha excede el ancho disponible, salta a la línea inferior
            if (xPos + childWidth > width - padding.right && xPos > padding.left)
            {
                xPos = padding.left;
                yPos += maxHeightInRow + spacingY;
                maxHeightInRow = 0f;
            }

            SetChildAlongPath(child, xPos, yPos, childWidth, childHeight);

            if (childHeight > maxHeightInRow)
            {
                maxHeightInRow = childHeight;
            }

            xPos += childWidth + spacingX;
        }
    }

    private void SetChildAlongPath(RectTransform child, float x, float y, float width, float height)
    {
        child.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        child.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

        Vector2 pivot = child.pivot;
        float posX = x + child.rect.width * pivot.x;
        float posY = -y - child.rect.height * (1f - pivot.y);
        child.anchoredPosition = new Vector2(posX, posY);
    }

    public override void CalculateLayoutInputVertical()
    {
        float width = rectTransform.rect.width;
        if (width <= 0) width = 100f;

        float xPos = padding.left;
        float yPos = padding.top;
        float maxHeightInRow = 0f;
        float totalHeight = padding.top;

        for (int i = 0; i < rectChildren.Count; i++)
        {
            RectTransform child = rectChildren[i];
            float childWidth = LayoutUtility.GetPreferredSize(child, 0);
            float childHeight = LayoutUtility.GetPreferredSize(child, 1);

            if (childWidth <= 0) childWidth = child.rect.width;
            if (childHeight <= 0) childHeight = child.rect.height;

            if (xPos + childWidth > width - padding.right && xPos > padding.left)
            {
                xPos = padding.left;
                yPos += maxHeightInRow + spacingY;
                maxHeightInRow = 0f;
            }

            if (childHeight > maxHeightInRow)
            {
                maxHeightInRow = childHeight;
            }

            xPos += childWidth + spacingX;
        }

        totalHeight = yPos + maxHeightInRow + padding.bottom;
        SetLayoutInputForAxis(totalHeight, totalHeight, totalHeight, 1);
    }
}