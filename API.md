# חוזה API

בסיס: `/api` · JSON ב־camelCase · זמנים ב־ISO 8601 UTC.

## GET /api/portfolio
מחזיר את המאגרים הציבוריים של בעל הפורטפוליו המוגדר בשרת.

דוגמת תגובה (`200`):
```json
{
  "username": "developer",
  "repositories": [
    {
      "name": "sample-api",
      "description": "Example project",
      "githubUrl": "https://github.com/developer/sample-api",
      "homepageUrl": null,
      "languages": ["C#", "JavaScript"],
      "lastCommitAt": "2026-12-01T12:00:00Z",
      "stars": 12,
      "pullRequestsCount": 5
    }
  ]
}
```

- `lastCommitAt` עשוי להיות `null` במאגר ריק.
- `homepageUrl` עשוי להיות `null`.
- `pullRequestsCount` = מספר PRs הכולל, פתוחים וסגורים; לא מספר Issues.
- תוצאה נשמרת ב־Cache ל־5 דקות.

## GET /api/repositories/search
פרמטרים אופציונליים:

| פרמטר | טיפוס | תיאור |
|---|---|---|
| `name` | string | טקסט לחיפוש בשם מאגר |
| `language` | string | שפת תכנות |
| `username` | string | בעל המאגר |
| `page` | int | ברירת מחדל 1 |
| `pageSize` | int | ברירת מחדל 20, מקסימום 100 |

נדרש לפחות אחד מבין `name`, `language`, `username`.

דוגמה:
```http
GET /api/repositories/search?name=portfolio&language=C%23&page=1&pageSize=20
```

תגובה (`200`):
```json
{
  "totalCount": 2,
  "page": 1,
  "pageSize": 20,
  "items": [
    {
      "name": "portfolio-api",
      "owner": "developer",
      "description": "Example",
      "githubUrl": "https://github.com/developer/portfolio-api",
      "homepageUrl": null,
      "primaryLanguage": "C#",
      "stars": 8,
      "updatedAt": "2026-12-01T12:00:00Z"
    }
  ]
}
```

`totalCount` הוא ערך שמחזיר GitHub Search; ייתכן ש־GitHub מגביל את כמות התוצאות הניתנות לדפדוף. חיפוש מחזיר רק מאגרים ציבוריים.

## שגיאות
```json
{ "error": "GitHub service is temporarily unavailable" }
```

- `400` — פרמטרים לא תקינים או חיפוש ללא מסננים.
- `429` — מגבלת בקשות, כאשר ניתן לזהות אותה.
- `502` — כשל ב־GitHub.
- `500` — כשל פנימי.
