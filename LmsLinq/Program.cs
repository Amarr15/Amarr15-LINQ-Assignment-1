using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);




// Q01

var today = new DateTime(2026, 3, 15);

var methodResults = db.StudentList
    .Where(student =>
        student.AdmissionDate.Year == 2025
        && (student.User.LastLoginAtUtc == null ||
            student.User.LastLoginAtUtc <= today.AddDays(-30)))
    .OrderBy(student => student.User.LastLoginAtUtc.HasValue)
    .ThenBy(student => student.User.LastLoginAtUtc)
    .Select(student => new
    {
        student.StudentNumber,
        StudentName = $"{student.User.FirstName} {student.User.LastName}",
        LastLogin = student.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"
    });

foreach (var studentResult in methodResults)
    Console.WriteLine($"{studentResult.StudentNumber}  {studentResult.StudentName}  last login: {studentResult.LastLogin}");

Console.WriteLine();

var queryResults =
    from student in db.StudentList
    join user in db.UserList on student.UserId equals user.Id
    let lastLogin = user.LastLoginAtUtc
    where student.AdmissionDate.Year == 2025
        && (lastLogin == null || lastLogin <= today.AddDays(-30))
    orderby lastLogin.HasValue, lastLogin
    select new
    {
        student.StudentNumber,
        StudentName = $"{user.FirstName} {user.LastName}",
        LastLogin = lastLogin?.ToString("yyyy-MM-dd") ?? "never"
    };

foreach (var studentResult in queryResults)
    Console.WriteLine($"{studentResult.StudentNumber}  {studentResult.StudentName}  last login: {studentResult.LastLogin}");





// Q02
var firstModuleMethod = db.CourseModuleList
    .Where(module => module.Course.Code == "CS101")
    .OrderBy(module => module.SortOrder)
    .First();

var lessonPlanMethod = db.LessonList
    .Where(lesson => lesson.ModuleId == firstModuleMethod.Id)
    .OrderBy(lesson => lesson.SortOrder)
    .Select(lesson => new
    {
        lesson.SortOrder,
        lesson.Title,
        Minutes = lesson.EstimatedMinutes ?? 0
    });

foreach (var lessonPlan in lessonPlanMethod)
    Console.WriteLine($"{lessonPlan.SortOrder}. {lessonPlan.Title} ({lessonPlan.Minutes} min)");

Console.WriteLine($"Total time: {lessonPlanMethod.Sum(lessonPlan => lessonPlan.Minutes)} min");
Console.WriteLine();

var firstModuleQuery =
    (from module in db.CourseModuleList
     where module.Course.Code == "CS101"
     orderby module.SortOrder
     select module)
    .First();

var lessonPlanQuery =
    from lesson in db.LessonList
    where lesson.ModuleId == firstModuleQuery.Id
    orderby lesson.SortOrder
    select new
    {
        lesson.SortOrder,
        lesson.Title,
        Minutes = lesson.EstimatedMinutes ?? 0
    };

foreach (var lessonPlan in lessonPlanQuery)
    Console.WriteLine($"{lessonPlan.SortOrder}. {lessonPlan.Title} ({lessonPlan.Minutes} min)");

Console.WriteLine($"Total time: {lessonPlanQuery.Sum(lessonPlan => lessonPlan.Minutes)} min");




// Q03
var emptySections = db.SectionList
    .Where(section =>
        section.Term.TermCode == "2026-SPRING"
        && !section.Enrollments.Any()) //Any() asks Is there any enrollment within this section? If there is one or more students => (true) If there are no students => (false)
    .OrderBy(section => section.SectionCode)
    .Select(section => new
    {
        section.SectionCode,
        CourseTitle = section.Course.Title,
        section.Capacity
    });

foreach (var emptySection in emptySections)
    Console.WriteLine($"{emptySection.SectionCode}  {emptySection.CourseTitle}  (capacity {emptySection.Capacity})");





// Q04
var seniorInstructors = db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instructor => instructor.HireDate)
    .Take(5)
    .Select(instructor => new
    {
        instructor.HireDate,
        InstructorName = $"{instructor.User.FirstName} {instructor.User.LastName}",
        instructor.AcademicTitle
    });

foreach (var instructorResult in seniorInstructors)
    Console.WriteLine($"{instructorResult.HireDate:yyyy-MM-dd}  {instructorResult.InstructorName}, {instructorResult.AcademicTitle}");





// Q05
var studentWeek = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Student.StudentNumber == "S202500108"
        && enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.EnrollmentStatus.Code == "ENROLLED")
    .SelectMany(
        enrollment => enrollment.Section.MeetingSlots,
        (enrollment, meetingSlot) => new
        {
            meetingSlot.DayCode,
            meetingSlot.StartTime,
            meetingSlot.EndTime,
            CourseCode = enrollment.Section.Course.Code,
            CourseTitle = enrollment.Section.Course.Title,
            Room = enrollment.Section.Location
        })//(Each Enrollment can have multiple Meeting Slots this process flatten the nested collections and converts them into a single unified collection of items)
    .OrderBy(meeting =>
        meeting.DayCode == 'S' ? 0
        : meeting.DayCode == 'M' ? 1
        : meeting.DayCode == 'T' ? 2
        : meeting.DayCode == 'W' ? 3
        : meeting.DayCode == 'R' ? 4
        : 5)
    .ThenBy(meeting => meeting.StartTime);

foreach (var meeting in studentWeek)
    Console.WriteLine($"{meeting.DayCode} {meeting.StartTime:HH:mm}-{meeting.EndTime:HH:mm}  {meeting.CourseCode} {meeting.CourseTitle}  @ {meeting.Room}");






// Q06
var instructorSections = db.SectionInstructorList
    .Where(sectionInstructor =>
        sectionInstructor.Instructor.EmployeeNumber == "EMP-2015-1000"
        && sectionInstructor.Section.Term.TermCode == "2026-SPRING"
        && sectionInstructor.Section.Term.StartDate <= DateOnly.FromDateTime(today)
        && sectionInstructor.Section.Term.EndDate >= DateOnly.FromDateTime(today))
    .Select(sectionInstructor => new
    {
        sectionInstructor.Section.SectionCode,
        sectionInstructor.Section.Capacity,
        EnrolledCount = sectionInstructor.Section.Enrollments.Count(
            enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"),
        WaitlistCount = sectionInstructor.Section.Enrollments.Count(
            enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")
    })
    .OrderByDescending(section => section.EnrolledCount * 1.0 / section.Capacity)
    .ThenBy(section => section.SectionCode)
    .Select(section => new
    {
        section.SectionCode,
        section.EnrolledCount,
        section.Capacity,
        FillPercent = (int)Math.Round(section.EnrolledCount * 100.0 / section.Capacity),
        section.WaitlistCount
    });

foreach (var section in instructorSections)
    Console.WriteLine($"{section.SectionCode}  {section.EnrolledCount}/{section.Capacity} ({section.FillPercent}%)  waitlist {section.WaitlistCount}");





// Q07
var paymentMethodSummaries = db.PaymentMethodList
    .Select(paymentMethod => new
    {
        paymentMethod.Name,
        paymentMethod.SortOrder,
        TotalCollected = paymentMethod.Payments.Sum(payment => payment.Amount),
        LargestPayment = paymentMethod.Payments
            .Select(payment => payment.Amount)
            .DefaultIfEmpty(0m)
            .Max()
    })
    .OrderByDescending(paymentMethod => paymentMethod.TotalCollected)
    .ThenBy(paymentMethod => paymentMethod.SortOrder);

foreach (var paymentMethod in paymentMethodSummaries)
    Console.WriteLine($"{paymentMethod.Name}  total collected: {paymentMethod.TotalCollected:0.00}  largest payment: {paymentMethod.LargestPayment:0.00}");






// Q08
var availableInstructors = db.InstructorList
    .Where(instructor =>
        !instructor.SectionAssignments.Any(
            sectionInstructor => sectionInstructor.Section.Term.TermCode == "2026-SPRING"))
    .Select(instructor => new
    {
        DepartmentCode = instructor.Department.Code,
        InstructorName = $"{instructor.User.FirstName} {instructor.User.LastName}",
        instructor.AcademicTitle
    });

foreach (var instructor in availableInstructors)
    Console.WriteLine($"{instructor.DepartmentCode}  {instructor.InstructorName} ({instructor.AcademicTitle})");








// Q09
var globalSearchTerm = "data";
var globalSearchResults = db.CourseList
    .Where(course => course.Title.Contains(globalSearchTerm, StringComparison.OrdinalIgnoreCase))
    .Select(course => new
    {
        ResultType = "Course",
        course.Code,
        Name = course.Title
    })
    .Concat(db.ProgramList
        .Where(program => program.Name.Contains(globalSearchTerm, StringComparison.OrdinalIgnoreCase))
        .Select(program => new
        {
            ResultType = "Program",
            program.Code,
            Name = program.Name
        }))
    .Concat(db.DepartmentList
        .Where(department => department.Name.Contains(globalSearchTerm, StringComparison.OrdinalIgnoreCase))
        .Select(department => new
        {
            ResultType = "Department",
            department.Code,
            Name = department.Name
        }));

Console.WriteLine($"{globalSearchResults.Count()} results; Courses tab:");

foreach (var searchResult in globalSearchResults.Where(searchResult => searchResult.ResultType == "Course"))
    Console.WriteLine($"{searchResult.Code} {searchResult.Name}");








// Q10
var promotionCandidates = db.SectionList
    .Where(section =>
        section.Term.TermCode == "2026-SPRING"
        && section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity) < section.Capacity)
    .SelectMany(
        section => section.Enrollments
            .Where(enrollment =>
                enrollment.EnrollmentStatus.Code == "WAITLIST"
                && enrollment.WaitlistPosition.HasValue)
            .OrderBy(enrollment => enrollment.WaitlistPosition)
            .Take(1),
        (section, enrollment) => new
        {
            section.SectionCode,
            StudentNumber = enrollment.Student.StudentNumber,
            WaitlistPosition = enrollment.WaitlistPosition.GetValueOrDefault()
        })
    .OrderBy(promotion => promotion.SectionCode);

foreach (var promotion in promotionCandidates)
    Console.WriteLine($"{promotion.SectionCode}: promote {promotion.StudentNumber} (waitlist #{promotion.WaitlistPosition})");






// Q11
var rosterPageTwo = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.SectionCode == "CS101-T6-S1"
        && enrollment.EnrollmentStatus.Code == "ENROLLED")
    .OrderBy(enrollment => enrollment.Student.User.LastName)
    .ThenBy(enrollment => enrollment.Student.User.FirstName)
    .Skip(10)
    .Take(10)
    .Select(enrollment =>
        $"{enrollment.Student.User.LastName}, {enrollment.Student.User.FirstName}");

Console.WriteLine(string.Join(" | ", rosterPageTwo));







// Q12
var invoice = db.InvoiceList
    .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
    .First();

var invoiceLines = invoice.Items
    .Select(invoiceLine => new
    {
        invoiceLine.Description,
        LineAmount = invoiceLine.LineAmount ?? 0m
    });

foreach (var invoiceLine in invoiceLines)
    Console.WriteLine($"{invoiceLine.Description}  {invoiceLine.LineAmount:0.00} {invoice.CurrencyCode}");

var totalPaid = invoice.Payments.Sum(payment => payment.Amount);
Console.WriteLine($"Paid: {totalPaid:0.00} {invoice.CurrencyCode}");
Console.WriteLine($"Left: {invoice.TotalAmount - totalPaid:0.00} {invoice.CurrencyCode}");






// Q13
var unpaidStudentEmailBatches = db.InvoiceList
    .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
    .Select(invoice => invoice.Student.User.Email)
    .Distinct()
    .OrderBy(email => email)
    .Chunk(100);

foreach (var emailBatch in unpaidStudentEmailBatches)
    Console.WriteLine($"batch of {emailBatch.Length}: {emailBatch.First()} .. {emailBatch.Last()}");







// Q14
var advisorStudent = db.StudentList
    .First(student => student.StudentNumber == "S202400059");

// Memberships refer to the programs that a student is enrolled in
var advisorProgram = advisorStudent.Memberships
    .First(membership => membership.IsActive)
    .Program;

var passedCourseIds = advisorStudent.Enrollments
    .Where(enrollment =>
        enrollment.EnrollmentStatus.Code == "COMPLETED"
        && enrollment.FinalScore.HasValue
        && enrollment.FinalScore.Value >= enrollment.Section.Course.PassingScore)
    .Select(enrollment => enrollment.Section.CourseId)
    .Distinct()
    .Where(courseId => advisorProgram.ProgramCourses.Any(programCourse => programCourse.CourseId == courseId))
    .ToList();

var eligibleCourseCodes = advisorProgram.ProgramCourses
    .Where(programCourse => !passedCourseIds.Contains(programCourse.CourseId))
    .Where(programCourse => programCourse.Course.Prerequisites.All(prerequisite =>
        advisorStudent.Enrollments.Any(enrollment =>
            enrollment.Section.CourseId == prerequisite.PrerequisiteCourseId
            && enrollment.EnrollmentStatus.Code == "COMPLETED"
            && enrollment.FinalScore.HasValue
            && enrollment.FinalScore.Value >= prerequisite.MinimumGradePercent)))
    .Select(programCourse => programCourse.Course.Code)
    .OrderBy(courseCode => courseCode);

Console.WriteLine($"{advisorProgram.Code}, passed {passedCourseIds.Count} courses");
Console.WriteLine(string.Join(", ", eligibleCourseCodes));







// Q15
var probationAbsences = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2026-SPRING"
        && enrollment.Student.CurrentGpa.HasValue
        && enrollment.Student.CurrentGpa.Value < 2.0m
        && enrollment.EnrollmentStatus.Code == "ENROLLED"
        && enrollment.ProgramMembership.Program.DepartmentId == enrollment.Section.Course.DepartmentId
        && enrollment.AttendanceRecords.Any(
            attendanceRecord => attendanceRecord.AttendanceStatus.Code == "ABSENT"))
    .OrderBy(enrollment => enrollment.Student.Id)
    .ThenBy(enrollment => enrollment.Section.Course.Code)
    .Select(enrollment => new
    {
        enrollment.Student.StudentNumber,
        Gpa = enrollment.Student.CurrentGpa.GetValueOrDefault(),
        CourseCode = enrollment.Section.Course.Code
    });

foreach (var probationAbsence in probationAbsences)
    Console.WriteLine($"{probationAbsence.StudentNumber} {probationAbsence.Gpa:0.00}  {probationAbsence.CourseCode}");








// Q16
var perfectAttendanceEnrollments = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.EnrollmentStatus.Code == "ENROLLED"
        && enrollment.Section.AttendanceSessions.Any()
        && enrollment.Section.AttendanceSessions.All(attendanceSession =>
            enrollment.AttendanceRecords.Any(attendanceRecord =>
                attendanceRecord.AttendanceSessionId == attendanceSession.Id
                && attendanceRecord.AttendanceStatus.CountsAsPresent
                && attendanceRecord.AttendanceStatus.Code != "LATE"
                && attendanceRecord.MinutesLate == 0)))
    .Select(enrollment => new
    {
        enrollment.Student.StudentNumber,
        CourseCode = enrollment.Section.Course.Code,
        SessionCount = enrollment.Section.AttendanceSessions.Count
    });

foreach (var perfectAttendance in perfectAttendanceEnrollments)
    Console.WriteLine($"{perfectAttendance.StudentNumber}  {perfectAttendance.CourseCode}  ({perfectAttendance.SessionCount} sessions)");








// Q17
var atRiskStudents = db.StudentList
    .Where(student =>
        student.CurrentGpa.HasValue
        && student.CurrentGpa.Value < 2.0m
        && student.Enrollments.Any(enrollment =>
            enrollment.Section.Term.TermCode == "2026-SPRING"
            && enrollment.EnrollmentStatus.Code == "ENROLLED"))
    .Select(student => new
    {
        student.StudentNumber,
        Gpa = student.CurrentGpa.GetValueOrDefault(),
        OwedAmount = student.Invoices
            .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
            .Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
    })
    .Where(student => student.OwedAmount > 0)
    .OrderBy(student => student.Gpa)
    .ThenByDescending(student => student.OwedAmount);

foreach (var atRiskStudent in atRiskStudents)
    Console.WriteLine($"{atRiskStudent.StudentNumber}  GPA {atRiskStudent.Gpa:0.00}  owes {atRiskStudent.OwedAmount}");







// Q18
var hardestCourses = db.EnrollmentList
    .Where(enrollment =>
        enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.FinalScore.HasValue)
    .GroupBy(enrollment => enrollment.Section.Course)
    .Select(courseEnrollments => new
    {
        CourseCode = courseEnrollments.Key.Code,
        AverageScore = courseEnrollments.Average(enrollment => enrollment.FinalScore.GetValueOrDefault()),
        LowestScore = courseEnrollments.Min(enrollment => enrollment.FinalScore.GetValueOrDefault()),
        HighestScore = courseEnrollments.Max(enrollment => enrollment.FinalScore.GetValueOrDefault())
    })
    .OrderBy(course => course.AverageScore)
    .Take(5);

foreach (var course in hardestCourses)
    Console.WriteLine($"{course.CourseCode}  avg {course.AverageScore:0.00}  min {course.LowestScore:0.00}  max {course.HighestScore:0.00}");




// Q19
var transcriptStudent = db.StudentList
    .First(student => student.StudentNumber == "S202300178");
var transcriptRows = transcriptStudent.Enrollments
    .Where(enrollment => enrollment.FinalGrade != null && enrollment.FinalScore.HasValue)
    .OrderBy(enrollment => enrollment.Section.Term.Id)
    .ThenBy(enrollment => enrollment.Section.Course.Code)
    .Select(enrollment => new
    {
        TermCode = enrollment.Section.Term.TermCode,
        CourseCode = enrollment.Section.Course.Code,
        Grade = enrollment.FinalGrade ?? "",
        CourseCredits = enrollment.Section.Course.CreditHours,
        CreditsEarned = enrollment.EnrollmentStatus.Code == "COMPLETED"
            && enrollment.FinalScore.GetValueOrDefault() >= enrollment.Section.Course.PassingScore
                ? enrollment.Section.Course.CreditHours : 0m
    });

foreach (var transcriptRow in transcriptRows)
    Console.WriteLine($"{transcriptRow.TermCode}  {transcriptRow.CourseCode}  {transcriptRow.Grade}  {transcriptRow.CourseCredits:0.#}h");

Console.WriteLine($"Credits earned: {transcriptRows.Sum(transcriptRow => transcriptRow.CreditsEarned):0.#}h");
var lastTermStudied = transcriptStudent.Enrollments
    .OrderByDescending(enrollment => enrollment.Section.Term.Id)
    .Select(enrollment => enrollment.Section.Term.TermCode)
    .FirstOrDefault() ?? "none";
Console.WriteLine($"Last term studied: {lastTermStudied}");





// Q20
var coursesNeedingSections = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .GroupBy(section => section.Course)
    .Where(courseSections =>
        courseSections.All(section =>
            section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity)
            * 100.0 / section.Capacity >= 80)
        && courseSections.Any(section =>
            section.Enrollments.Any(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")))
    .Select(courseSections => new
    {
        CourseCode = courseSections.Key.Code,
        SectionCount = courseSections.Count()
    });

foreach (var course in coursesNeedingSections)
    Console.WriteLine($"{course.CourseCode}: {course.SectionCount} sections");



//لو وصلت هنا صلي علي النبي