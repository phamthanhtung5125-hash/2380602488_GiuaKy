import 'dart:async';
import 'package:flutter/material.dart';
import '../models/exam_models.dart';
import '../services/api_service.dart';
import 'exam_result_screen.dart';

class ExamTakingScreen extends StatefulWidget {
  final StartExamData examData;
  const ExamTakingScreen({super.key, required this.examData});

  @override
  State<ExamTakingScreen> createState() => _ExamTakingScreenState();
}

class _ExamTakingScreenState extends State<ExamTakingScreen> {
  late int _remainingSeconds;
  late int _totalSeconds;
  Timer? _timer;
  int _currentIndex = 0;
  bool _isLocked = false;
  bool _submitting = false;
  bool _lowTimeWarned = false;

  @override
  void initState() {
    super.initState();
    _totalSeconds = widget.examData.remainingSeconds;
    _remainingSeconds = widget.examData.remainingSeconds;
    _timer = Timer.periodic(const Duration(seconds: 1), (_) {
      if (!mounted || _isLocked) return;
      if (_remainingSeconds <= 1) {
        setState(() {
          _remainingSeconds = 0;
          _isLocked = true;
        });
        _timer?.cancel();
        _performSubmit(isAuto: true);
      } else {
        setState(() => _remainingSeconds--);
        if (!_lowTimeWarned && _remainingSeconds <= 300) {
          _lowTimeWarned = true;
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              backgroundColor: Colors.orange,
              content: Text('Cảnh báo: Chỉ còn 5 phút nữa là hết giờ làm bài!'),
            ),
          );
        }
      }
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  String _formatTime(int sec) {
    final m = (sec ~/ 60).toString().padLeft(2, '0');
    final s = (sec % 60).toString().padLeft(2, '0');
    return '$m:$s';
  }

  int get _answeredCount => widget.examData.questions
      .where((q) => q.selectedOptionId != null)
      .length;

  Future<void> _selectOption(StudentQuestion q, StudentOption? opt) async {
    if (_isLocked || _submitting) return;
    setState(() {
      if (opt == null || q.selectedOptionId == opt.optionId) {
        // Cancel / deselect choice
        q.selectedOptionId = null;
        q.selectedDisplayKey = null;
      } else {
        q.selectedOptionId = opt.optionId;
        q.selectedDisplayKey = opt.displayKey;
      }
    });

    try {
      await ApiService.instance.saveAnswer(
        attemptId: widget.examData.attemptId,
        questionId: q.questionId,
        selectedOptionId: q.selectedOptionId,
      );
    } catch (_) {
      // Local selection preserved and synced on SubmitExam
    }
  }

  Future<void> _confirmAndSubmit() async {
    if (_submitting) return;
    final total = widget.examData.questions.length;
    final unanswered = total - _answeredCount;

    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Xác nhận nộp bài'),
        content: Text(
          unanswered > 0
              ? 'Bạn còn $unanswered/$total câu chưa trả lời.\nBạn có chắc chắn muốn nộp bài sớm không?'
              : 'Bạn đã hoàn thành tất cả $total câu hỏi. Xác nhận nộp bài?',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: const Text('Làm tiếp'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Nộp bài'),
          ),
        ],
      ),
    );
    if (ok == true) {
      await _performSubmit(isAuto: false);
    }
  }

  Future<void> _performSubmit({required bool isAuto}) async {
    if (_submitting) return;
    setState(() {
      _submitting = true;
      _isLocked = true;
    });
    _timer?.cancel();

    try {
      final spent = _totalSeconds - _remainingSeconds;
      final result = await ApiService.instance.submitExam(
        attemptId: widget.examData.attemptId,
        isAutoSubmitted: isAuto,
        timeSpentSeconds: spent,
        questions: widget.examData.questions,
      );
      if (!mounted) return;
      Navigator.of(context).pushReplacement(
        MaterialPageRoute(builder: (_) => ExamResultScreen(result: result)),
      );
    } catch (e) {
      if (!mounted) return;
      setState(() => _submitting = false);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
            content: Text(
                'Lỗi nộp bài: ${e.toString().replaceFirst('Exception: ', '')}')),
      );
    }
  }

  void _openNavigatorSheet() {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      builder: (ctx) => DraggableScrollableSheet(
        expand: false,
        initialChildSize: 0.65,
        maxChildSize: 0.9,
        builder: (_, scrollCtrl) => Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            children: [
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Text(
                    'Bảng điều hướng câu hỏi ($_answeredCount/${widget.examData.questions.length})',
                    style: const TextStyle(
                        fontSize: 16, fontWeight: FontWeight.bold),
                  ),
                  IconButton(
                    icon: const Icon(Icons.close),
                    onPressed: () => Navigator.pop(ctx),
                  ),
                ],
              ),
              const SizedBox(height: 8),
              Expanded(
                child: GridView.builder(
                  controller: scrollCtrl,
                  gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                    crossAxisCount: 6,
                    mainAxisSpacing: 8,
                    crossAxisSpacing: 8,
                  ),
                  itemCount: widget.examData.questions.length,
                  itemBuilder: (_, idx) {
                    final q = widget.examData.questions[idx];
                    final answered = q.selectedOptionId != null;
                    final isCurr = idx == _currentIndex;
                    return InkWell(
                      onTap: () {
                        setState(() => _currentIndex = idx);
                        Navigator.pop(ctx);
                      },
                      child: Container(
                        alignment: Alignment.center,
                        decoration: BoxDecoration(
                          color: isCurr
                              ? const Color(0xFF2F80ED)
                              : answered
                                  ? Colors.green.shade100
                                  : Colors.grey.shade200,
                          borderRadius: BorderRadius.circular(8),
                          border: Border.all(
                            color: isCurr
                                ? const Color(0xFF2F80ED)
                                : answered
                                    ? Colors.green
                                    : Colors.grey.shade400,
                          ),
                        ),
                        child: Text(
                          '${q.displayQuestionNumber}',
                          style: TextStyle(
                            fontWeight: FontWeight.bold,
                            color: isCurr ? Colors.white : Colors.black87,
                          ),
                        ),
                      ),
                    );
                  },
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final q = widget.examData.questions[_currentIndex];
    final passage = q.passageGroupId != null
        ? widget.examData.passageMap[q.passageGroupId]
        : null;
    final isLowTime = _remainingSeconds <= 300;

    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) async {
        if (!didPop) {
          await _confirmAndSubmit();
        }
      },
      child: Scaffold(
        appBar: AppBar(
          title: Text('Part ${q.partNumber} • Câu ${q.displayQuestionNumber}'),
          actions: [
            Container(
              margin: const EdgeInsets.symmetric(vertical: 10, horizontal: 6),
              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
              decoration: BoxDecoration(
                color: isLowTime ? Colors.red.shade100 : const Color(0xFFE6EFFF),
                borderRadius: BorderRadius.circular(20),
              ),
              child: Row(
                children: [
                  Icon(Icons.timer,
                      size: 18, color: isLowTime ? Colors.red : const Color(0xFF2F80ED)),
                  const SizedBox(width: 4),
                  Text(
                    _formatTime(_remainingSeconds),
                    style: TextStyle(
                      fontWeight: FontWeight.bold,
                      color: isLowTime ? Colors.red : const Color(0xFF2F80ED),
                    ),
                  ),
                ],
              ),
            ),
            IconButton(
              tooltip: 'Bảng câu hỏi',
              icon: const Icon(Icons.grid_view_rounded),
              onPressed: _openNavigatorSheet,
            ),
            TextButton(
              onPressed: _submitting ? null : _confirmAndSubmit,
              child: const Text('NỘP BÀI',
                  style: TextStyle(fontWeight: FontWeight.bold)),
            ),
          ],
        ),
        body: Column(
          children: [
            LinearProgressIndicator(
              value: _answeredCount / widget.examData.questions.length,
            ),
            if (_isLocked)
              Container(
                width: double.infinity,
                color: Colors.red.shade50,
                padding: const EdgeInsets.all(8),
                child: const Text(
                  'Đã hết thời gian làm bài. Đang tự động thu bài...',
                  textAlign: TextAlign.center,
                  style: TextStyle(color: Colors.red, fontWeight: FontWeight.bold),
                ),
              ),
            Expanded(
              child: SingleChildScrollView(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    if (passage != null) _buildPassageCard(passage),
                    if (passage != null) const SizedBox(height: 16),
                    Card(
                      elevation: 2,
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(14),
                      ),
                      child: Padding(
                        padding: const EdgeInsets.all(16),
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Row(
                              mainAxisAlignment: MainAxisAlignment.spaceBetween,
                              children: [
                                Text(
                                  'Câu ${q.displayQuestionNumber}',
                                  style: const TextStyle(
                                      fontSize: 16,
                                      fontWeight: FontWeight.bold,
                                      color: const Color(0xFF2F80ED)),
                                ),
                                if (q.selectedOptionId != null && !_isLocked)
                                  TextButton.icon(
                                    onPressed: () => _selectOption(q, null),
                                    icon: const Icon(Icons.clear, size: 16),
                                    label: const Text('Hủy chọn'),
                                  ),
                              ],
                            ),
                            if (q.content.isNotEmpty) ...[
                              const SizedBox(height: 8),
                              Text(
                                q.content,
                                style: const TextStyle(
                                    fontSize: 16, height: 1.4),
                              ),
                            ],
                            const SizedBox(height: 14),
                            ...q.options.map((opt) {
                              final selected =
                                  q.selectedOptionId == opt.optionId;
                              return Container(
                                margin: const EdgeInsets.only(bottom: 10),
                                child: InkWell(
                                  onTap: _isLocked
                                      ? null
                                      : () => _selectOption(q, opt),
                                  borderRadius: BorderRadius.circular(12),
                                  child: Container(
                                    padding: const EdgeInsets.all(14),
                                    decoration: BoxDecoration(
                                      color: selected
                                          ? const Color(0xFFE6EFFF)
                                          : Colors.grey.shade50,
                                      borderRadius: BorderRadius.circular(12),
                                      border: Border.all(
                                        color: selected
                                            ? const Color(0xFF2F80ED)
                                            : Colors.grey.shade300,
                                        width: selected ? 2 : 1,
                                      ),
                                    ),
                                    child: Row(
                                      children: [
                                        CircleAvatar(
                                          radius: 15,
                                          backgroundColor: selected
                                              ? const Color(0xFF2F80ED)
                                              : Colors.grey.shade300,
                                          child: Text(
                                            opt.displayKey,
                                            style: TextStyle(
                                              color: selected
                                                  ? Colors.white
                                                  : Colors.black87,
                                              fontWeight: FontWeight.bold,
                                            ),
                                          ),
                                        ),
                                        const SizedBox(width: 12),
                                        Expanded(
                                          child: Text(
                                            opt.content,
                                            style: TextStyle(
                                              fontSize: 15,
                                              fontWeight: selected
                                                  ? FontWeight.w600
                                                  : FontWeight.normal,
                                            ),
                                          ),
                                        ),
                                      ],
                                    ),
                                  ),
                                ),
                              );
                            }),
                          ],
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ),
            SafeArea(
              child: Padding(
                padding:
                    const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
                child: Row(
                  children: [
                    Expanded(
                      child: OutlinedButton.icon(
                        onPressed: _currentIndex > 0
                            ? () => setState(() => _currentIndex--)
                            : null,
                        icon: const Icon(Icons.chevron_left),
                        label: const Text('Câu trước'),
                      ),
                    ),
                    const SizedBox(width: 12),
                    Expanded(
                      child: FilledButton.icon(
                        onPressed: _currentIndex <
                                widget.examData.questions.length - 1
                            ? () => setState(() => _currentIndex++)
                            : _confirmAndSubmit,
                        icon: Icon(_currentIndex <
                                widget.examData.questions.length - 1
                            ? Icons.chevron_right
                            : Icons.check),
                        label: Text(_currentIndex <
                                widget.examData.questions.length - 1
                            ? 'Câu tiếp'
                            : 'Nộp bài'),
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildPassageCard(StudentPassage passage) {
    return Card(
      color: Colors.amber.shade50,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
      child: Padding(
        padding: const EdgeInsets.all(14),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              passage.title,
              style: const TextStyle(
                  fontWeight: FontWeight.bold, color: Colors.brown),
            ),
            const Divider(),
            if (passage.imageUrls.isNotEmpty) ...[
              ...passage.imageUrls.map(
                (url) => Padding(
                  padding: const EdgeInsets.only(bottom: 10),
                  child: ClipRRect(
                    borderRadius: BorderRadius.circular(8),
                    child: Image.network(
                      ApiService.instance.resolveMediaUrl(url),
                      fit: BoxFit.contain,
                      errorBuilder: (_, _, _) => const Padding(
                        padding: EdgeInsets.all(8),
                        child: Text('Không tải được ảnh bài đọc'),
                      ),
                    ),
                  ),
                ),
              ),
            ],
            Text(
              passage.contentText,
              style: const TextStyle(fontSize: 14.5, height: 1.45),
            ),
          ],
        ),
      ),
    );
  }
}
