# Kiến trúc & Cơ sở dữ liệu — Ứng dụng thi TOEIC Reading (MSSV: 2380602488)

## 1. Sơ đồ ERD (Entity Relationship Diagram)

```mermaid
erDiagram
    AbpUsers ||--o{ TOEICExamAttempts : "làm bài"
    TOEICExams ||--|{ TOEICExamParts : "gồm 3 phần (5, 6, 7)"
    TOEICExams ||--o{ TOEICPublishedExamVersions : "xuất bản"
    TOEICExams ||--o{ TOEICExamAttempts : "lượt thi"

    TOEICExamParts ||--o{ TOEICPassageGroups : "nhóm bài đọc (Part 6, 7)"
    TOEICExamParts ||--|{ TOEICQuestions : "chứa câu hỏi"

    TOEICPassageGroups ||--o{ TOEICQuestions : "câu hỏi phụ thuộc"

    TOEICQuestions ||--|{ TOEICQuestionOptions : "4 đáp án A-D"
    TOEICQuestions ||--o{ TOEICPublishedQuestionOrders : "thứ tự đã trộn"
    TOEICQuestions ||--o{ TOEICAttemptAnswers : "bài làm"

    TOEICPublishedExamVersions ||--|{ TOEICPublishedQuestionOrders : "snapshot trộn đề"
    TOEICPublishedExamVersions ||--o{ TOEICExamAttempts : "thi theo bản trộn"

    TOEICExamAttempts ||--o{ TOEICAttemptAnswers : "chi tiết câu trả lời"
    TOEICQuestionOptions ||--o{ TOEICAttemptAnswers : "đáp án đã chọn"
```

## 2. Quy tắc bộ Tag Word (.docx)
- `[2380602488_PART5]`, `[2380602488_PART6]`, `[2380602488_PART7]`
- `[2380602488_SHUFFLE_Q:true/false]` (Part 5: `true`, Part 6 & 7: `false`)
- `[2380602488_SHUFFLE_A:true/false]`
- `[2380602488_PASSAGE] ... [2380602488_END_PASSAGE]` (chứa text và/hoặc ảnh nhúng)
- `[2380602488_Q{số}]`, `[2380602488_A{số}_A..D]`, `[2380602488_KEY{số}:X]`, `[2380602488_HINT{số}]`

## 3. Tài khoản mặc định
- **Giảng viên / Admin**: `giangvien` / `123qwe` (hoặc `admin` / `123qwe`)
- **Sinh viên**: `sv01` … `sv04` / `123qwe` (tenant Default)
