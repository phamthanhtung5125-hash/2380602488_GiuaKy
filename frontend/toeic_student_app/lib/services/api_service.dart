import 'dart:convert';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:http/http.dart' as http;
import '../models/exam_models.dart';

class ApiService {
  ApiService._();
  static final ApiService instance = ApiService._();

  // Web (Chrome) gọi thẳng localhost; Android Emulator dùng 10.0.2.2 để tới localhost của máy host.
  // Có thể ghi đè khi chạy: flutter run --dart-define=API_BASE_URL=http://<ip>:5100
  String baseUrl = const String.fromEnvironment('API_BASE_URL').isNotEmpty
      ? const String.fromEnvironment('API_BASE_URL')
      : (kIsWeb ? 'http://localhost:5100' : 'http://10.0.2.2:5100');
  String? accessToken;
  String? currentUserName;

  Map<String, String> get _headers => {
        'Content-Type': 'application/json',
        if (accessToken != null) 'Authorization': 'Bearer $accessToken',
      };

  String resolveMediaUrl(String relativeUrl) {
    if (relativeUrl.startsWith('http')) return relativeUrl;
    return '$baseUrl$relativeUrl';
  }

  dynamic _unwrapAbp(http.Response res) {
    final body = jsonDecode(res.body) as Map<String, dynamic>;
    if (res.statusCode >= 200 && res.statusCode < 300 && body['success'] == true) {
      return body['result'];
    }
    final err = body['error'];
    final msg = err is Map<String, dynamic>
        ? (err['message'] ?? 'Lỗi máy chủ (${res.statusCode})')
        : 'Lỗi máy chủ (${res.statusCode})';
    throw Exception(msg);
  }

  Future<void> login(String username, String password) async {
    final res = await http.post(
      Uri.parse('$baseUrl/api/TokenAuth/Authenticate'),
      headers: {'Content-Type': 'application/json'},
      body: jsonEncode({
        'userNameOrEmailAddress': username.trim(),
        'password': password,
        'rememberClient': true,
      }),
    );
    final result = _unwrapAbp(res) as Map<String, dynamic>;
    accessToken = result['accessToken'] as String;
    currentUserName = username.trim();
  }

  void logout() {
    accessToken = null;
    currentUserName = null;
  }

  Future<List<PublishedExam>> getPublishedExams() async {
    final res = await http.get(
      Uri.parse('$baseUrl/api/services/app/StudentExam/GetPublishedExams'),
      headers: _headers,
    );
    final list = _unwrapAbp(res) as List<dynamic>;
    return list
        .map((e) => PublishedExam.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<StartExamData> startExam(int examId) async {
    final res = await http.post(
      Uri.parse('$baseUrl/api/services/app/StudentExam/StartExam?examId=$examId'),
      headers: _headers,
    );
    final result = _unwrapAbp(res) as Map<String, dynamic>;
    return StartExamData.fromJson(result);
  }

  Future<void> saveAnswer({
    required int attemptId,
    required int questionId,
    int? selectedOptionId,
  }) async {
    final res = await http.post(
      Uri.parse('$baseUrl/api/services/app/StudentExam/SaveAnswer'),
      headers: _headers,
      body: jsonEncode({
        'attemptId': attemptId,
        'questionId': questionId,
        'selectedOptionId': selectedOptionId,
      }),
    );
    _unwrapAbp(res);
  }

  Future<ExamResult> submitExam({
    required int attemptId,
    required bool isAutoSubmitted,
    required int timeSpentSeconds,
    required List<StudentQuestion> questions,
  }) async {
    final answers = questions
        .map((q) => {
              'questionId': q.questionId,
              'selectedOptionId': q.selectedOptionId,
            })
        .toList();

    final res = await http.post(
      Uri.parse('$baseUrl/api/services/app/StudentExam/SubmitExam'),
      headers: _headers,
      body: jsonEncode({
        'attemptId': attemptId,
        'isAutoSubmitted': isAutoSubmitted,
        'timeSpentSeconds': timeSpentSeconds,
        'answers': answers,
      }),
    );
    final result = _unwrapAbp(res) as Map<String, dynamic>;
    return ExamResult.fromJson(result);
  }

  Future<ExamResult> getAttemptResult(int attemptId) async {
    final res = await http.get(
      Uri.parse(
          '$baseUrl/api/services/app/StudentExam/GetAttemptResult?attemptId=$attemptId'),
      headers: _headers,
    );
    final result = _unwrapAbp(res) as Map<String, dynamic>;
    return ExamResult.fromJson(result);
  }

  Future<List<MyAttemptSummary>> getMyAttempts() async {
    final res = await http.get(
      Uri.parse('$baseUrl/api/services/app/StudentExam/GetMyAttempts'),
      headers: _headers,
    );
    final list = _unwrapAbp(res) as List<dynamic>;
    return list
        .map((e) => MyAttemptSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }
}
