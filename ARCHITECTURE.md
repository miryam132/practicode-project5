# ארכיטקטורה ותכנון טכני

## מבנה מינימלי
```text
GitHubPortfolio/
├── GitHubPortfolio.Api/
│   ├── Controllers/
│   │   └── GitHubController.cs
│   ├── Services/
│   │   └── GitHubService.cs
│   ├── Models/
│   │   └── GitHubDtos.cs
│   ├── Configuration/
│   │   └── GitHubOptions.cs
│   ├── Program.cs
│   └── appsettings.json
└── GitHubPortfolio.sln
```

לא להוסיף ממשקים רק לשם הממשקים. אם נדרשות בדיקות עם Mock, אפשר להוסיף `IGitHubService` מאוחר יותר.

## אחריות רכיבים
- **Controller:** קבלת פרמטרים, ולידציה בסיסית, החזרת HTTP. ללא לוגיקת GitHub.
- **GitHubService:** Octokit, הרכבת DTO, Cache של Portfolio, טיפול בתשובות GitHub.
- **DTOs:** מבנה JSON יציב; לא להחזיר ישירות אובייקטי Octokit.
- **GitHubOptions:** `Username`, `Token` באמצעות `IOptions<GitHubOptions>`.

## זרימת Portfolio
1. בקשת `GET /api/portfolio`.
2. בדיקת `IMemoryCache` לפי מפתח קבוע המתייחס למשתמש המוגדר.
3. ב־Cache hit מחזירים את התוצאה מיד.
4. ב־Cache miss שולפים רשימת repositories ציבוריים של המשתמש (כולל דפדוף אם יש יותר מעמוד אחד).
5. לכל repo שולפים שפות, commit אחרון ומספר PRs; כוכבים ו־homepage זמינים במטא־דאטה של repo.
6. ממפים ל־DTO, שומרים ל־5 דקות ומחזירים.

**ביצועים:** יש להימנע מ־N+1 מופרז. מספר קריאות GitHub גדל עם מספר המאגרים. הגבלת מקביליות (למשל 4 קריאות במקביל) יכולה לקצר זמן בלי להעמיס. אין להסתמך על `OpenIssuesCount` כספירת PRs: הוא כולל גם Issues. אם משתמשים ב־Search API לספירה, להביא בחשבון rate limits נפרדים. ב־MVP אפשר להחזיר `pullRequestsCount` כסך PRs פתוחים וסגורים, ולתעד את שיטת הספירה שנבחרה.

**Commit אחרון:** להחזיר `null` למאגר ריק; לטפל גם במאגרים שבהם אין branch ברירת מחדל.

## זרימת Search
1. `GET /api/repositories/search` עם פרמטרים אופציונליים.
2. בונים שאילתה עבור GitHub SearchRepositories באמצעות Octokit; מוסיפים מסננים רק אם נמסרו.
3. מבצעים חיפוש ציבורי ומחזירים עמוד תוצאות בסיסי; לא מעשירים כל תוצאה בשפות ו־commits כדי להימנע מעשרות קריאות.
4. אם לא נמסר אף מסנן, מחזירים `400` במקום חיפוש בלתי מוגבל.

## הגדרות ואבטחה
`appsettings.json` (ללא סודות):
```json
{
  "GitHub": {
    "Username": "your-github-username"
  }
}
```

פיתוח:
```bash
dotnet user-secrets init --project GitHubPortfolio.Api
dotnet user-secrets set "GitHub:Token" "YOUR_TOKEN" --project GitHubPortfolio.Api
```

ב־Production: משתנה סביבה `GitHub__Token`. אין לשמור Token בקוד, ב־Git או בלוגים. להשתמש בהרשאות מינימליות; עבור מאגרים ציבוריים בלבד ייתכן שאין צורך בהרשאות תוכן פרטיות כלל. ליצור `GitHubClient` פעם אחת באמצעות DI, עם `ProductHeaderValue`, ולשייך Credentials לפי ההגדרות.

## Cache
- `services.AddMemoryCache()`; `AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)`.
- רק `GetPortfolio` נשמר ב־Cache. תוצאות חיפוש אינן נשמרות.
- למנוע Cache stampede באמצעות `SemaphoreSlim` או מנגנון single-flight פשוט, עם בדיקה חוזרת בתוך הנעילה.
- ב־GitHub error לא להכניס תגובת שגיאה ל־Cache.
- TTL מתאים לשרת יחיד; Cache מתאפס בהפעלה מחדש, וזה תקין.

## שגיאות
- `400` עבור פרמטרים לא תקינים; `429` כאשר GitHub מגביל בקשות (ככל שניתן למפות במדויק); `502` עבור כשל בשירות GitHub; `500` עבור שגיאה פנימית לא צפויה.
- להשתמש ב־`ILogger` ולא לחשוף חריגות פנימיות או Token בתגובה.

## אתגר אופציונלי — Cache לפי פעילות
אפשר לבדוק פעילות משתמש מאז השליפה הקודמת ולרענן רק אם השתנתה, אך פעילות המשתמש אינה בהכרח משקפת את כל השינויים במאגרים (למשל כוכבים או PRs של אחרים). לכן **אין להחליף את TTL באופן מוחלט** בבדיקת פעילות. אם מממשים: לשמור TTL מקסימלי ולבצע בדיקה קלה בתדירות מוגבלת, לא בכל בקשה.
