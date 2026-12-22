import 'package:flutter/material.dart';
import '../models/exam_models.dart';
import '../services/api_service.dart';
import 'exam_result_screen.dart';
import 'exam_taking_screen.dart';
import 'login_screen.dart';

class ExamListScreen extends StatefulWidget {
  const ExamListScreen({super.key});

  @override
  State<ExamListScreen> createState() => _ExamListScreenState();
}

class _ExamListScreenState extends State<ExamListScreen> {
  int _tabIndex = 0;
  bool _loading = true;
  String? _error;
  List<PublishedExam> _exams = [];
  List<MyAttemptSummary> _attempts = [];

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  Future<void> _loadData() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final exams = await ApiService.instance.getPublishedExams();
      final attempts = await ApiService.instance.getMyAttempts();
      if (!mounted) return;
      setState(() {
        _exams = exams;
        _attempts = attempts;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _error = e.toString().replaceFirst('Exception: ', '');
      });
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _startExam(PublishedExam exam) async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(exam.title),
        content: Text(
          'Bài thi gồm ${exam.totalQuestions} câu (Part 5, 6, 7), thời gian làm bài ${exam.durationMinutes} phút.\n\nBạn đã sẵn sàng bắt đầu tính giờ?',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: const Text('Để sau'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Bắt đầu thi'),
          ),
        ],
      ),
    );
    if (confirm != true || !mounted) return;

    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (_) => const Center(child: CircularProgressIndicator()),
    );

    try {
      final data = await ApiService.instance.startExam(exam.id);
      if (!mounted) return;
      Navigator.pop(context); // close loader
      await Navigator.push(
        context,
        MaterialPageRoute(builder: (_) => ExamTakingScreen(examData: data)),
      );
      _loadData();
    } catch (e) {
      if (!mounted) return;
      Navigator.pop(context);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.toString().replaceFirst('Exception: ', ''))),
      );
    }
  }

  Future<void> _openAttemptResult(int attemptId) async {
    showDialog(
      context: context,
      barrierDismissible: false,
      builder: (_) => const Center(child: CircularProgressIndicator()),
    );
    try {
      final result = await ApiService.instance.getAttemptResult(attemptId);
      if (!mounted) return;
      Navigator.pop(context);
      Navigator.push(
        context,
        MaterialPageRoute(builder: (_) => ExamResultScreen(result: result)),
      );
    } catch (e) {
      if (!mounted) return;
      Navigator.pop(context);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.toString().replaceFirst('Exception: ', ''))),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final user = ApiService.instance.currentUserName ?? 'Sinh viên';
    return Scaffold(
      appBar: AppBar(
        title: Text(_tabIndex == 0 ? 'Danh sách đề thi' : 'Lịch sử làm bài'),
        actions: [
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 8),
            child: Center(
              child: Chip(
                avatar: const Icon(Icons.person, size: 16),
                label: Text(user),
              ),
            ),
          ),
          IconButton(
            tooltip: 'Đăng xuất',
            icon: const Icon(Icons.logout),
            onPressed: () {
              ApiService.instance.logout();
              Navigator.of(context).pushReplacement(
                MaterialPageRoute(builder: (_) => const LoginScreen()),
              );
            },
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: _loadData,
        child: _buildBody(),
      ),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _tabIndex,
        onDestinationSelected: (i) => setState(() => _tabIndex = i),
        destinations: const [
          NavigationDestination(
            icon: Icon(Icons.assignment_outlined),
            selectedIcon: Icon(Icons.assignment),
            label: 'Đề thi',
          ),
          NavigationDestination(
            icon: Icon(Icons.history),
            selectedIcon: Icon(Icons.history_edu),
            label: 'Kết quả của tôi',
          ),
        ],
      ),
    );
  }

  Widget _buildBody() {
    if (_loading) {
      return const Center(child: CircularProgressIndicator());
    }
    if (_error != null) {
      return ListView(
        children: [
          const SizedBox(height: 80),
          Icon(Icons.error_outline, size: 56, color: Colors.red.shade400),
          const SizedBox(height: 12),
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 24),
            child: Text(_error!, textAlign: TextAlign.center),
          ),
          const SizedBox(height: 16),
          Center(
            child: FilledButton.icon(
              onPressed: _loadData,
              icon: const Icon(Icons.refresh),
              label: const Text('Thử lại'),
            ),
          ),
        ],
      );
    }

    if (_tabIndex == 0) {
      if (_exams.isEmpty) {
        return ListView(
          children: const [
            SizedBox(height: 100),
            Icon(Icons.inbox_outlined, size: 64, color: Colors.grey),
            SizedBox(height: 12),
            Text(
              'Hiện chưa có đề thi nào được xuất bản.',
              textAlign: TextAlign.center,
              style: TextStyle(color: Colors.grey, fontSize: 16),
            ),
          ],
        );
      }

      return ListView.builder(
        padding: const EdgeInsets.all(16),
        itemCount: _exams.length,
        itemBuilder: (ctx, idx) {
          final exam = _exams[idx];
          return Card(
            margin: const EdgeInsets.only(bottom: 14),
            shape:
                RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Expanded(
                        child: Text(
                          exam.title,
                          style: const TextStyle(
                              fontSize: 18, fontWeight: FontWeight.bold),
                        ),
                      ),
                      if (exam.bestScore != null)
                        Chip(
                          label: Text('Cao nhất: ${exam.bestScore}/${exam.maxScore}'),
                          backgroundColor: Colors.green.shade50,
                        ),
                    ],
                  ),
                  if (exam.description != null &&
                      exam.description!.isNotEmpty) ...[
                    const SizedBox(height: 6),
                    Text(exam.description!,
                        style: TextStyle(color: Colors.grey[700])),
                  ],
                  const SizedBox(height: 12),
                  Wrap(
                    spacing: 12,
                    runSpacing: 6,
                    children: [
                      _infoTag(Icons.timer_outlined, '${exam.durationMinutes} phút'),
                      _infoTag(Icons.quiz_outlined, '${exam.totalQuestions} câu'),
                      _infoTag(Icons.star_outline, 'Thang ${exam.maxScore}'),
                    ],
                  ),
                  const SizedBox(height: 14),
                  SizedBox(
                    width: double.infinity,
                    child: FilledButton.icon(
                      onPressed: () => _startExam(exam),
                      icon: const Icon(Icons.play_arrow_rounded),
                      label: const Text('Bắt đầu làm bài'),
                    ),
                  ),
                ],
              ),
            ),
          );
        },
      );
    }

    if (_attempts.isEmpty) {
      return ListView(
        children: const [
          SizedBox(height: 100),
          Icon(Icons.history, size: 64, color: Colors.grey),
          SizedBox(height: 12),
          Text(
            'Bạn chưa hoàn thành bài thi nào.',
            textAlign: TextAlign.center,
            style: TextStyle(color: Colors.grey, fontSize: 16),
          ),
        ],
      );
    }

    return ListView.builder(
      padding: const EdgeInsets.all(16),
      itemCount: _attempts.length,
      itemBuilder: (ctx, idx) {
        final item = _attempts[idx];
        return Card(
          margin: const EdgeInsets.only(bottom: 12),
          child: ListTile(
            leading: CircleAvatar(
              child: Text('${item.score}'),
            ),
            title: Text(item.examTitle,
                style: const TextStyle(fontWeight: FontWeight.bold)),
            subtitle: Text(
                'Đúng ${item.correctCount}/${item.totalQuestions} câu • Điểm ${item.score}/${item.maxScore}'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () => _openAttemptResult(item.attemptId),
          ),
        );
      },
    );
  }

  Widget _infoTag(IconData icon, String text) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Icon(icon, size: 16, color: const Color(0xFF2F80ED)),
        const SizedBox(width: 4),
        Text(text, style: const TextStyle(fontWeight: FontWeight.w500)),
      ],
    );
  }
}
