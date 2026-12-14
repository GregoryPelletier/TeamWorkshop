using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows everyone's credits scrolling up on the credits scroll, under the team's names.
// The text comes from the files in Assets/Resources/Credits (one for each person, read in file name order).
// In those files, lines that start with # are notes and are never shown; the first shown line is the
// person's name, and a line that ends with a colon (:) is a heading. Put this on the credits panel.
public class CreditsCrawl : MonoBehaviour
{
    [Tooltip("The part of the scroll the credits scroll inside (0 to 1 across and up the panel).")]
    public Vector2 areaBottomLeft = new Vector2(0.2f, 0.19f);
    public Vector2 areaTopRight = new Vector2(0.8f, 0.345f);
    [Tooltip("How fast the credits move up (panel units per second).")]
    public float scrollSpeed = 35f;
    [Tooltip("Seconds to wait (while the scroll unrolls) before the credits start moving.")]
    public float startDelay = 1f;
    public float textSize = 26f;
    public Color textColor = new Color(1f, 0.88f, 0.6f);
    public Color headingColor = new Color(1f, 0.72f, 0.25f);

    RectTransform crawlArea;
    RectTransform crawlText;
    TextMeshProUGUI creditsText;
    float shownTime;

    void OnEnable()
    {
        if (crawlArea == null)
        {
            BuildCrawl();
        }
        creditsText.text = ReadAllCredits();
        creditsText.ForceMeshUpdate();
        shownTime = 0f;
        StartAtBottom();
    }

    void BuildCrawl()
    {
        GameObject areaObject = new GameObject("Credits Crawl", typeof(RectTransform));
        crawlArea = areaObject.GetComponent<RectTransform>();
        crawlArea.SetParent(transform, false);
        crawlArea.anchorMin = areaBottomLeft;
        crawlArea.anchorMax = areaTopRight;
        crawlArea.offsetMin = Vector2.zero;
        crawlArea.offsetMax = Vector2.zero;
        areaObject.AddComponent<RectMask2D>();   // only the part inside the area shows

        GameObject textObject = new GameObject("Credits Text", typeof(RectTransform));
        crawlText = textObject.GetComponent<RectTransform>();
        crawlText.SetParent(crawlArea, false);
        crawlText.anchorMin = new Vector2(0f, 1f);
        crawlText.anchorMax = new Vector2(1f, 1f);
        crawlText.pivot = new Vector2(0.5f, 1f);
        crawlText.offsetMin = new Vector2(0f, 0f);
        crawlText.offsetMax = new Vector2(0f, 0f);
        creditsText = textObject.AddComponent<TextMeshProUGUI>();
        creditsText.fontSize = textSize;
        creditsText.color = textColor;
        creditsText.alignment = TextAlignmentOptions.Top;
        creditsText.textWrappingMode = TextWrappingModes.Normal;
        creditsText.raycastTarget = false;
        creditsText.outlineWidth = 0.15f;
        creditsText.outlineColor = new Color32(30, 15, 5, 255);
    }

    string ReadAllCredits()
    {
        return CreditsAsText(headingColor, "150%", "115%", "172%");
    }

    // everyone's file, one after another, ready to show (notes left out, names and headings stand out).
    // nameSize is how big the names are: "150%" for the title screen, a number of pixels for the ending.
    // A file with the note line "# show bigger" is shown a little bigger than the rest:
    // its lines at biggerSize and its name at biggerNameSize.
    public static string CreditsAsText(Color headingColor, string nameSize, string biggerSize, string biggerNameSize)
    {
        TextAsset[] creditFiles = Resources.LoadAll<TextAsset>("Credits");
        System.Array.Sort(creditFiles, (firstFile, secondFile) => string.CompareOrdinal(firstFile.name, secondFile.name));
        string headingHex = ColorUtility.ToHtmlStringRGB(headingColor);
        StringBuilder shownText = new StringBuilder();
        foreach (TextAsset oneFile in creditFiles)
        {
            // the lines to show from this file (notes and unfilled lines left out)
            System.Collections.Generic.List<string> keptLines = new System.Collections.Generic.List<string>();
            bool showBigger = false;
            foreach (string rawLine in oneFile.text.Replace("\r", "").Split('\n'))
            {
                string oneLine = rawLine.Trim();
                if (oneLine.StartsWith("#") && oneLine.TrimStart('#').Trim().StartsWith("show bigger"))
                {
                    showBigger = true;
                }
                if (oneLine.StartsWith("#") || oneLine == "(fill in)")
                {
                    continue;
                }
                if (keptLines.Count == 0 && oneLine.Length == 0)
                {
                    continue;
                }
                keptLines.Add(oneLine);
            }
            if (showBigger)
            {
                shownText.Append("<size=" + biggerSize + ">");
            }
            for (int lineIndex = 0; lineIndex < keptLines.Count; lineIndex++)
            {
                string oneLine = keptLines[lineIndex];
                if (lineIndex == 0)
                {
                    shownText.AppendLine("<size=" + (showBigger ? biggerNameSize : nameSize) + "><b><color=#" + headingHex + ">" + oneLine + "</color></b></size>");
                    continue;
                }
                if (oneLine.EndsWith(":"))
                {
                    // a heading with nothing under it yet is left out
                    bool hasLines = false;
                    for (int nextIndex = lineIndex + 1; nextIndex < keptLines.Count && !keptLines[nextIndex].EndsWith(":"); nextIndex++)
                    {
                        if (keptLines[nextIndex].Length > 0)
                        {
                            hasLines = true;
                        }
                    }
                    if (hasLines)
                    {
                        shownText.AppendLine("<b><color=#" + headingHex + ">" + oneLine.TrimEnd(':') + "</color></b>");
                    }
                    continue;
                }
                shownText.AppendLine(oneLine);
            }
            if (showBigger)
            {
                shownText.Append("</size>");
            }
            shownText.AppendLine();
            shownText.AppendLine();
        }
        return shownText.ToString();
    }

    // the text starts just below the bottom of the area, so it scrolls up into view
    void StartAtBottom()
    {
        crawlText.sizeDelta = new Vector2(0f, creditsText.preferredHeight);
        crawlText.anchoredPosition = new Vector2(0f, -crawlArea.rect.height);
    }

    void Update()
    {
        shownTime += Time.unscaledDeltaTime;
        if (shownTime < startDelay || crawlText == null)
        {
            return;
        }
        Vector2 textSpot = crawlText.anchoredPosition;
        textSpot.y += scrollSpeed * Time.unscaledDeltaTime;
        // once it has all gone past the top, it starts again from the bottom
        if (textSpot.y > creditsText.preferredHeight)
        {
            textSpot.y = -crawlArea.rect.height;
        }
        crawlText.anchoredPosition = textSpot;
    }
}
