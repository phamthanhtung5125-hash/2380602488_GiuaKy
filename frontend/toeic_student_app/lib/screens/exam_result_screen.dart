import 'package:flutter/material.dart';
import '../models/exam_models.dart';

class ExamResultScreen extends StatefulWidget {
  final ExamResult result;
  const ExamResultScreen({super.key, required this.result});

  @override
  State<ExamResultScreen> createState() => _ExamResultScreenState();
}

class _ExamResultScreenState extends State<ExamResultScreen> {
  String _filter = 'ALL'; // ALL, WRONG, SKIPPED, CORRECT

  @override
  Widget build(BuildContext context) {
    final r = widget.result;
    final filtered = r.details.where((d) {
      if (_filter == 'WRONG') return !d.isCorrect && !d.isSkipped;
      if (_filter == 'SKIPPED') return d.isSkipped;
      if (_filter == 'CORRECT') return d.isCorrect;
      return true;
    }).toList();

    return Scaffold(
      appBar: AppBar(
        title: const Text('Kết quả bài thi'),
      ),
      body: Column(
        children: [
          Container(
            width: double.infinity,
            margin: const EdgeInsets.all(16),
            padding: const EdgeInsets.all(20),
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: [const Color(0xFF2F80ED), const Color(0xFF2F80ED)],
              ),
              borderRadius: BorderRadius.circular(18),
            ),
            child: Column(
              children: [
                Text(
                  r.examTitle,
                  style: const TextStyle(color: Colors.white70, fontSize: 14),
                ),
                const SizedBox(height: 6),
                Text(
                  '${r.score} / ${r.maxScore}',
                  style: const TextStyle(
                    color: Colors.white,
                    fontSize: 36,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                const SizedBox(height: 12),
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                  children: [
                    _statPill('Đúng', '${r.correctCount}', Colors.green.shade200),
                    _statPill('Sai', '${r.wrongCount}', Colors.red.shade200),
                    _statPill('Bỏ qua', '${r.skippedCount}', Colors.amber.shade200),
                  ],
                ),
              ],
            ),
          ),
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.symmetric(horizontal: 16),
            child: Row(
              children: [
                _filterChip('ALL', 'Tất cả (${r.totalQuestions})'),
                const SizedBox(width: 8),
                _filterChip('WRONG', 'Sai (${r.wrongCount})'),
                const SizedBox(width: 8),
                _filterChip('SKIPPED', 'Bỏ qua (${r.skippedCount})'),
                const SizedBox(width: 8),
                _filterChip('CORRECT', 'Đúng (${r.correctCount})'),
              ],
            ),
          ),
          const SizedBox(height: 8),
          Expanded(
            child: ListView.builder(
              padding: const EdgeInsets.all(16),
              itemCount: filtered.length,
              itemBuilder: (_, idx) {
                final d = filtered[idx];
                final color = d.isCorrect
                    ? Colors.green
                    : d.isSkipped
                        ? Colors.orange
                        : Colors.red;
                return Card(
                  margin: const EdgeInsets.only(bottom: 10),
                  child: Padding(
                    padding: const EdgeInsets.all(14),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            CircleAvatar(
                              radius: 14,
                              backgroundColor: color.shade100,
                              child: Icon(
                                d.isCorrect
                                    ? Icons.check
                                    : d.isSkipped
                                        ? Icons.remove
                                        : Icons.close,
                                size: 16,
                                color: color,
                              ),
                            ),
                            const SizedBox(width: 10),
                            Text(
                              'Part ${d.partNumber} • Câu ${d.displayQuestionNumber}',
                              style: const TextStyle(fontWeight: FontWeight.bold),
                            ),
                            const Spacer(),
                            Text(
                              'Chọn: ${d.selectedDisplayKey ?? "-"} | Đúng: ${d.correctDisplayKey ?? "-"}',
                              style: TextStyle(
                                color: color,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ],
                        ),
                        if (d.questionContent.isNotEmpty) ...[
                          const SizedBox(height: 6),
                          Text(d.questionContent),
                        ],
                        if (d.correctOptionContent != null) ...[
                          const SizedBox(height: 6),
                          Text(
                            'Đáp án đúng (${d.correctDisplayKey}): ${d.correctOptionContent}',
                            style: const TextStyle(
                                color: Colors.green,
                                fontWeight: FontWeight.w500),
                          ),
                        ],
                        if (d.hint != null && d.hint!.isNotEmpty) ...[
                          const SizedBox(height: 6),
                          Container(
                            padding: const EdgeInsets.all(8),
                            decoration: BoxDecoration(
                              color: Colors.blue.shade50,
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: Text(
                              'Gợi ý: ${d.hint}',
                              style: TextStyle(
                                  fontSize: 13, color: Colors.blue.shade900),
                            ),
                          ),
                        ],
                      ],
                    ),
                  ),
                );
              },
            ),
          ),
        ],
      ),
    );
  }

  Widget _statPill(String label, String val, Color color) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 6),
      decoration: BoxDecoration(
        color: Colors.white.withValues(alpha: 0.15),
        borderRadius: BorderRadius.circular(12),
      ),
      child: Column(
        children: [
          Text(val,
              style: TextStyle(
                  color: color, fontSize: 18, fontWeight: FontWeight.bold)),
          Text(label, style: const TextStyle(color: Colors.white, fontSize: 12)),
        ],
      ),
    );
  }

  Widget _filterChip(String key, String label) {
    return ChoiceChip(
      label: Text(label),
      selected: _filter == key,
      onSelected: (_) => setState(() => _filter = key),
    );
  }
}
