import 'package:flutter_test/flutter_test.dart';
import 'package:toeic_student_app/main.dart';

void main() {
  testWidgets('App renders login screen', (WidgetTester tester) async {
    await tester.pumpWidget(const ToeicStudentApp());
    expect(find.text('TOEIC Reading'), findsOneWidget);
  });
}
