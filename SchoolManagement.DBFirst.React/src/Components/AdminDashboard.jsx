
import { useCallback, useEffect, useMemo, useState } from "react";
import axios from "axios";
import "./AdminDashboard.css";

const api = axios.create({ baseURL: "/api" });

// Attach the logged-in Admin's JWT to API requests.
api.interceptors.request.use((config) => {
    try {
        const savedSession = JSON.parse(
            localStorage.getItem("schoolSession") || "null"
        );

        if (savedSession?.token) {
            config.headers.Authorization = `Bearer ${savedSession.token}`;
        }
    } catch {
        // API errors will be displayed in the dashboard.
    }

    return config;
});

// Supports both PascalCase and camelCase API properties.
const read = (obj, ...keys) => {
    for (const key of keys) {
        if (obj?.[key] !== undefined && obj?.[key] !== null) {
            return obj[key];
        }
    }

    return "";
};

// Handles normal arrays and common wrapped API responses.
const unwrap = (response) => {
    const data = response?.data ?? response;

    if (Array.isArray(data)) return data;
    if (Array.isArray(data?.$values)) return data.$values;
    if (Array.isArray(data?.items)) return data.items;
    if (Array.isArray(data?.data)) return data.data;
    if (Array.isArray(data?.data?.$values)) return data.data.$values;

    return [];
};

const dateOnly = (value) => {
    if (!value) return "";
    return String(value).slice(0, 10);
};

const messageFrom = (error) =>
    error?.response?.data?.message ||
    (typeof error?.response?.data === "string"
        ? error.response.data
        : "") ||
    error?.message ||
    "Something went wrong. Please try again.";

const emptyStudent = {
    name: "",
    dob: "",
    email: "",
    admissionNumber: "",
    class: "",
    password: "",
};

const emptyTeacher = {
    name: "",
    dob: "",
    email: "",
    employeeNumber: "",
    subject: "",
    password: "",
};

const emptyRecord = {
    studentId: "",
    subject: "",
    assessmentName: "",
    marksObtained: "",
    maximumMarks: "",
    academicYear: "",
    remarks: "",
};

const sections = [
    ["overview", "Overview", "⌂"],
    ["applications", "Teacher applications", "▤"],
    ["students", "Students", "♙"],
    ["teachers", "Teachers", "♟"],
    ["records", "Academic records", "▦"],
];

export default function AdminDashboard({ session, onLogout }) {
    const [activeSection, setActiveSection] = useState("overview");

    const [students, setStudents] = useState([]);
    const [teachers, setTeachers] = useState([]);
    const [records, setRecords] = useState([]);
    const [pending, setPending] = useState([]);
    const [onHold, setOnHold] = useState([]);

    const [loading, setLoading] = useState(true);
    const [busy, setBusy] = useState(false);

    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");

    const [search, setSearch] = useState("");
    const [modal, setModal] = useState(null);
    const [form, setForm] = useState({});
    const [reviewNotes, setReviewNotes] = useState("");

    // Load all Admin dashboard information.
    const loadAll = useCallback(async () => {
        setLoading(true);
        setError("");

        const results = await Promise.allSettled([
            api.get("/Students"),
            api.get("/Teachers"),
            api.get("/AcademicRecords"),
            api.get("/AdminTeacherApplications"),
            api.get("/AdminTeacherApplications/on-hold"),
        ]);

        const setters = [
            setStudents,
            setTeachers,
            setRecords,
            setPending,
            setOnHold,
        ];

        const labels = [
            "students",
            "teachers",
            "academic records",
            "pending applications",
            "on-hold applications",
        ];

        const failures = [];

        results.forEach((result, index) => {
            if (result.status === "fulfilled") {
                setters[index](unwrap(result.value));
            } else {
                setters[index]([]);
                failures.push(
                    `${labels[index]}: ${messageFrom(result.reason)}`
                );
            }
        });

        if (failures.length > 0) {
            setError(
                `Some dashboard information could not be loaded. ${failures.join(
                    " | "
                )}`
            );
        }

        setLoading(false);
    }, []);

    useEffect(() => {
        void Promise.resolve().then(() => loadAll());
    }, [loadAll]);

    // The API provides pending and on-hold application lists separately.
    const allApplications = useMemo(
        () => [
            ...pending.map((item) => ({
                ...item,
                _bucket: "Pending",
            })),
            ...onHold.map((item) => ({
                ...item,
                _bucket: "OnHold",
            })),
        ],
        [pending, onHold]
    );

    // Search current section.
    const filtered = useMemo(() => {
        let source = [];

        if (activeSection === "students") source = students;
        if (activeSection === "teachers") source = teachers;
        if (activeSection === "records") source = records;
        if (activeSection === "applications") source = allApplications;

        const term = search.trim().toLowerCase();

        if (!term) return source;

        return source.filter((item) =>
            Object.values(item).some((value) =>
                String(value ?? "").toLowerCase().includes(term)
            )
        );
    }, [
        activeSection,
        students,
        teachers,
        records,
        allApplications,
        search,
    ]);

    // Navigate to a dashboard section.
    const navigateTo = (section) => {
        setActiveSection(section);
        setSearch("");
        setError("");
        setNotice("");
    };

    // Open an empty create form.
    const openCreate = (kind) => {
        setError("");
        setNotice("");

        if (kind === "student") {
            setForm({ ...emptyStudent });
        } else if (kind === "teacher") {
            setForm({ ...emptyTeacher });
        } else {
            setForm({ ...emptyRecord });
        }

        setModal({
            kind,
            mode: "create",
        });
    };

    // Open an edit form with existing values.
    const openEdit = (kind, item) => {
        setError("");
        setNotice("");

        if (kind === "student") {
            setForm({
                name: read(item, "name", "Name"),
                dob: dateOnly(read(item, "dob", "Dob")),
                email: read(item, "email", "Email"),
                admissionNumber: read(
                    item,
                    "admissionNumber",
                    "AdmissionNumber"
                ),
                class: read(item, "class", "Class"),
            });
        } else if (kind === "teacher") {
            setForm({
                name: read(item, "name", "Name"),
                dob: dateOnly(read(item, "dob", "Dob")),
                email: read(item, "email", "Email"),
                employeeNumber: read(
                    item,
                    "employeeNumber",
                    "EmployeeNumber"
                ),
                subject: read(item, "subject", "Subject"),
            });
        } else {
            setForm({
                studentId: read(item, "studentId", "StudentId"),
                subject: read(item, "subject", "Subject"),
                assessmentName: read(
                    item,
                    "assessmentName",
                    "AssessmentName"
                ),
                marksObtained: read(
                    item,
                    "marksObtained",
                    "MarksObtained"
                ),
                maximumMarks: read(
                    item,
                    "maximumMarks",
                    "MaximumMarks"
                ),
                academicYear: read(
                    item,
                    "academicYear",
                    "AcademicYear"
                ),
                remarks: read(item, "remarks", "Remarks"),
            });
        }

        setModal({
            kind,
            mode: "edit",
            item,
        });
    };

    const updateField = (event) => {
        const { name, value } = event.target;

        setForm((current) => ({
            ...current,
            [name]: value,
        }));
    };

    // Create or update student, teacher, or academic record.
    const saveForm = async (event) => {
        event.preventDefault();

        if (!modal) return;

        setBusy(true);
        setError("");
        setNotice("");

        try {
            const { kind, mode, item } = modal;

            const id =
                kind === "student"
                    ? read(item, "studentId", "StudentId")
                    : kind === "teacher"
                        ? read(item, "teacherId", "TeacherId")
                        : read(item, "recordId", "RecordId");

            if (kind === "student") {
                const payload = {
                    name: form.name.trim(),
                    dob: form.dob,
                    email: form.email.trim(),
                    admissionNumber: form.admissionNumber.trim(),
                    class: form.class.trim(),
                };

                if (mode === "create") {
                    payload.password = form.password;
                    await api.post("/Students", payload);
                } else {
                    await api.put(`/Students/${id}`, payload);
                }
            } else if (kind === "teacher") {
                const payload = {
                    name: form.name.trim(),
                    dob: form.dob,
                    email: form.email.trim(),
                    employeeNumber: form.employeeNumber.trim(),
                    subject: form.subject.trim(),
                };

                if (mode === "create") {
                    payload.password = form.password;
                    await api.post("/Teachers", payload);
                } else {
                    await api.put(`/Teachers/${id}`, payload);
                }
            } else {
                const payload = {
                    studentId: Number(form.studentId),
                    subject: form.subject.trim(),
                    assessmentName: form.assessmentName.trim(),
                    marksObtained: Number(form.marksObtained),
                    maximumMarks: Number(form.maximumMarks),
                    academicYear: form.academicYear.trim(),
                    remarks: form.remarks.trim() || null,
                };

                if (mode === "create") {
                    await api.post("/AcademicRecords", payload);
                } else {
                    await api.put(`/AcademicRecords/${id}`, payload);
                }
            }

            setModal(null);

            setNotice(
                `${kind === "record"
                    ? "Academic record"
                    : kind.charAt(0).toUpperCase() + kind.slice(1)
                } ${mode === "create" ? "created" : "updated"} successfully.`
            );

            await loadAll();
        } catch (err) {
            setError(messageFrom(err));
        } finally {
            setBusy(false);
        }
    };

    // Soft-deactivate student or teacher.
    // The Activate/Deactivate toggle in the Teachers table uses this
    // function for teachers. Student behaviour remains unchanged.
    const deactivate = async (kind, item) => {
        const id =
            kind === "student"
                ? read(item, "studentId", "StudentId")
                : read(item, "teacherId", "TeacherId");

        const label =
            read(item, "name", "Name") || `${kind} #${id}`;

        const confirmed = window.confirm(
            `Deactivate ${label}? This preserves their existing records.`
        );

        if (!confirmed) return;

        setBusy(true);
        setError("");
        setNotice("");

        try {
            const endpoint =
                kind === "student" ? "/Students" : "/Teachers";

            await api.delete(`${endpoint}/${id}`);

            setNotice(`${label} was deactivated.`);

            await loadAll();
        } catch (err) {
            setError(messageFrom(err));
        } finally {
            setBusy(false);
        }
    };

    // Reactivate an inactive teacher account.
    const activateTeacher = async (item) => {
        const id = read(item, "teacherId", "TeacherId");
        const label =
            read(item, "name", "Name") || `Teacher #${id}`;

        const confirmed = window.confirm(
            `Activate ${label}? They will be able to sign in again.`
        );

        if (!confirmed) return;

        setBusy(true);
        setError("");
        setNotice("");

        try {
            await api.put(`/Teachers/${id}/reactivate`);

            setNotice(`${label} was activated successfully.`);

            await loadAll();
        } catch (err) {
            setError(messageFrom(err));
        } finally {
            setBusy(false);
        }
    };

    // Permanently delete a teacher profile while preserving history.
    const deleteTeacherPermanently = async (item) => {
        const id = read(item, "teacherId", "TeacherId");
        const label =
            read(item, "name", "Name") || `Teacher #${id}`;

        const confirmed = window.confirm(
            `PERMANENTLY DELETE ${label}?\n\n` +
            "This will permanently remove the teacher profile and employee number. " +
            "Their account will be disabled. Existing academic records and " +
            "application review history will be preserved.\n\n" +
            "This action cannot be undone. Continue?"
        );

        if (!confirmed) return;

        setBusy(true);
        setError("");
        setNotice("");

        try {
            await api.delete(`/Teachers/${id}/permanent`);

            setNotice(
                `${label}'s teacher profile was permanently deleted. Historical records were preserved.`
            );

            await loadAll();
        } catch (err) {
            setError(messageFrom(err));
        } finally {
            setBusy(false);
        }
    };

    // Permanently delete an academic record.
    const deleteRecord = async (item) => {
        const id = read(item, "recordId", "RecordId");

        const confirmed = window.confirm(
            `Delete academic record #${id}? This cannot be undone.`
        );

        if (!confirmed) return;

        setBusy(true);
        setError("");
        setNotice("");

        try {
            await api.delete(`/AcademicRecords/${id}`);

            setNotice("Academic record deleted.");

            await loadAll();
        } catch (err) {
            setError(messageFrom(err));
        } finally {
            setBusy(false);
        }
    };

    // Approve, hold, resume, or reject a teacher application.
    const reviewApplication = async (item, action) => {
        const id = read(item, "applicationId", "ApplicationId");

        setBusy(true);
        setError("");
        setNotice("");

        try {
            const endpoint =
                `/AdminTeacherApplications/${id}/${action}`;

            if (action === "resume") {
                await api.put(endpoint);
            } else {
                await api.put(endpoint, {
                    reviewNotes: reviewNotes.trim() || null,
                });
            }

            setReviewNotes("");
            setModal(null);

            const actionLabel = {
                approve: "approved",
                hold: "put on hold",
                resume: "resumed",
                reject: "rejected",
            }[action];

            setNotice(`Application ${actionLabel} successfully.`);

            await loadAll();
        } catch (err) {
            setError(messageFrom(err));
        } finally {
            setBusy(false);
        }
    };

    const startReview = (item, action) => {
        if (action === "resume") {
            reviewApplication(item, action);
            return;
        }

        setReviewNotes("");

        setModal({
            kind: "applicationReview",
            mode: action,
            item,
        });
    };

    const submitReview = async (event) => {
        event.preventDefault();

        await reviewApplication(modal.item, modal.mode);
    };

    // Reusable form input.
    const renderField = (
        label,
        name,
        type = "text",
        required = true,
        extra = {}
    ) => (
        <label className="admin-field" key={name}>
            <span>{label}</span>

            <input
                type={type}
                name={name}
                value={form[name] ?? ""}
                onChange={updateField}
                required={required}
                {...extra}
            />
        </label>
    );

    const renderStudentForm = () => (
        <>
            {renderField("Full name", "name")}
            {renderField("Date of birth", "dob", "date")}
            {renderField("Email address", "email", "email")}
            {renderField("Admission number", "admissionNumber")}
            {renderField("Class", "class")}

            {modal.mode === "create" &&
                renderField(
                    "Temporary password",
                    "password",
                    "password"
                )}
        </>
    );

    const renderTeacherForm = () => (
        <>
            {renderField("Full name", "name")}
            {renderField("Date of birth", "dob", "date")}
            {renderField("Email address", "email", "email")}
            {renderField("Employee number", "employeeNumber")}
            {renderField("Subject", "subject")}

            {modal.mode === "create" &&
                renderField(
                    "Temporary password",
                    "password",
                    "password"
                )}
        </>
    );

    const renderRecordForm = () => (
        <>
            {modal.mode === "create" && (
                <label className="admin-field">
                    <span>Student</span>

                    <select
                        name="studentId"
                        value={form.studentId}
                        onChange={updateField}
                        required
                    >
                        <option value="">Select an active student</option>

                        {students.map((student) => {
                            const id = read(
                                student,
                                "studentId",
                                "StudentId"
                            );

                            return (
                                <option key={id} value={id}>
                                    {read(student, "name", "Name")} —{" "}
                                    {read(
                                        student,
                                        "admissionNumber",
                                        "AdmissionNumber"
                                    )}
                                </option>
                            );
                        })}
                    </select>
                </label>
            )}

            {renderField("Subject", "subject")}
            {renderField("Assessment name", "assessmentName")}

            {renderField(
                "Marks obtained",
                "marksObtained",
                "number",
                true,
                { min: 0, step: "any" }
            )}

            {renderField(
                "Maximum marks",
                "maximumMarks",
                "number",
                true,
                { min: 0.01, step: "any" }
            )}

            {renderField("Academic year", "academicYear")}

            <label className="admin-field admin-field-wide">
                <span>Remarks (optional)</span>

                <textarea
                    name="remarks"
                    value={form.remarks ?? ""}
                    onChange={updateField}
                    rows="3"
                />
            </label>
        </>
    );

    // Render the current section's table.
    const renderTable = () => {
        if (activeSection === "students") {
            return (
                <div className="admin-table-wrap">
                    <table>
                        <thead>
                            <tr>
                                <th>Name</th>
                                <th>Admission no.</th>
                                <th>Class</th>
                                <th>Email</th>
                                <th>Date of birth</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filtered.map((item) => {
                                const id = read(
                                    item,
                                    "studentId",
                                    "StudentId"
                                );

                                return (
                                    <tr key={id}>
                                        <td>{read(item, "name", "Name")}</td>
                                        <td>
                                            {read(
                                                item,
                                                "admissionNumber",
                                                "AdmissionNumber"
                                            )}
                                        </td>
                                        <td>{read(item, "class", "Class")}</td>
                                        <td>{read(item, "email", "Email")}</td>
                                        <td>{dateOnly(read(item, "dob", "Dob"))}</td>

                                        <td className="admin-actions">
                                            <button
                                                type="button"
                                                onClick={() => openEdit("student", item)}
                                                disabled={busy}
                                            >
                                                Edit
                                            </button>

                                            <button
                                                type="button"
                                                className="danger"
                                                onClick={() => deactivate("student", item)}
                                                disabled={busy}
                                            >
                                                Deactivate
                                            </button>
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>

                    {filtered.length === 0 && (
                        <p className="admin-empty">No students found.</p>
                    )}
                </div>
            );
        }

        if (activeSection === "teachers") {
            return (
                <div className="admin-table-wrap">
                    <table>
                        <thead>
                            <tr>
                                <th>Name</th>
                                <th>Employee no.</th>
                                <th>Subject</th>
                                <th>Email</th>
                                <th>Date of birth</th>
                                <th>Status</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filtered.map((item) => {
                                const id = read(
                                    item,
                                    "teacherId",
                                    "TeacherId"
                                );

                                const isActive =
                                    read(item, "isActive", "IsActive") === true;

                                return (
                                    <tr key={id}>
                                        <td>{read(item, "name", "Name")}</td>
                                        <td>
                                            {read(
                                                item,
                                                "employeeNumber",
                                                "EmployeeNumber"
                                            )}
                                        </td>
                                        <td>{read(item, "subject", "Subject")}</td>
                                        <td>{read(item, "email", "Email")}</td>
                                        <td>{dateOnly(read(item, "dob", "Dob"))}</td>
                                        <td>
                                            <span
                                                className={`admin-status ${isActive ? "active" : "inactive"}`}
                                            >
                                                {isActive ? "Active" : "Inactive"}
                                            </span>
                                        </td>

                                        <td className="admin-actions admin-actions-wrap">
                                            <button
                                                type="button"
                                                onClick={() => openEdit("teacher", item)}
                                                disabled={busy || !isActive}
                                                title={
                                                    !isActive
                                                        ? "Activate this teacher before editing"
                                                        : "Edit teacher"
                                                }
                                            >
                                                Edit
                                            </button>

                                            {isActive ? (
                                                <button
                                                    type="button"
                                                    className="danger"
                                                    onClick={() => deactivate("teacher", item)}
                                                    disabled={busy}
                                                >
                                                    Deactivate
                                                </button>
                                            ) : (
                                                <button
                                                    type="button"
                                                    onClick={() => activateTeacher(item)}
                                                    disabled={busy}
                                                >
                                                    Activate
                                                </button>
                                            )}

                                            <button
                                                type="button"
                                                className="danger"
                                                onClick={() =>
                                                    deleteTeacherPermanently(item)
                                                }
                                                disabled={busy}
                                                title="Permanently delete this teacher profile"
                                            >
                                                Delete Permanently
                                            </button>
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>

                    {filtered.length === 0 && (
                        <p className="admin-empty">No teachers found.</p>
                    )}
                </div>
            );
        }

        if (activeSection === "records") {
            return (
                <div className="admin-table-wrap">
                    <table>
                        <thead>
                            <tr>
                                <th>Student</th>
                                <th>Subject</th>
                                <th>Assessment</th>
                                <th>Marks</th>
                                <th>Year</th>
                                <th>Created by</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filtered.map((item) => {
                                const id = read(
                                    item,
                                    "recordId",
                                    "RecordId"
                                );

                                return (
                                    <tr key={id}>
                                        <td>
                                            {read(item, "studentName", "StudentName")}
                                        </td>
                                        <td>{read(item, "subject", "Subject")}</td>
                                        <td>
                                            {read(
                                                item,
                                                "assessmentName",
                                                "AssessmentName"
                                            )}
                                        </td>
                                        <td>
                                            {read(
                                                item,
                                                "marksObtained",
                                                "MarksObtained"
                                            )}{" "}
                                            /{" "}
                                            {read(
                                                item,
                                                "maximumMarks",
                                                "MaximumMarks"
                                            )}
                                        </td>
                                        <td>
                                            {read(
                                                item,
                                                "academicYear",
                                                "AcademicYear"
                                            )}
                                        </td>
                                        <td>
                                            {read(
                                                item,
                                                "createdByName",
                                                "CreatedByName"
                                            )}
                                        </td>

                                        <td className="admin-actions">
                                            <button
                                                type="button"
                                                onClick={() => openEdit("record", item)}
                                                disabled={busy}
                                            >
                                                Edit
                                            </button>

                                            <button
                                                type="button"
                                                className="danger"
                                                onClick={() => deleteRecord(item)}
                                                disabled={busy}
                                            >
                                                Delete
                                            </button>
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>

                    {filtered.length === 0 && (
                        <p className="admin-empty">
                            No academic records found.
                        </p>
                    )}
                </div>
            );
        }

        if (activeSection === "applications") {
            return (
                <div className="admin-table-wrap">
                    <table>
                        <thead>
                            <tr>
                                <th>Applicant</th>
                                <th>Email</th>
                                <th>Employee no.</th>
                                <th>Subject</th>
                                <th>Submitted</th>
                                <th>Status</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filtered.map((item) => {
                                const id = read(
                                    item,
                                    "applicationId",
                                    "ApplicationId"
                                );

                                const status = read(item, "status", "Status");

                                return (
                                    <tr key={id}>
                                        <td>{read(item, "name", "Name")}</td>
                                        <td>{read(item, "email", "Email")}</td>
                                        <td>
                                            {read(
                                                item,
                                                "employeeNumber",
                                                "EmployeeNumber"
                                            )}
                                        </td>
                                        <td>{read(item, "subject", "Subject")}</td>
                                        <td>
                                            {dateOnly(
                                                read(item, "submittedAt", "SubmittedAt")
                                            )}
                                        </td>

                                        <td>
                                            <span
                                                className={`admin-status ${status === "OnHold"
                                                    ? "hold"
                                                    : "pending"
                                                    }`}
                                            >
                                                {status}
                                            </span>
                                        </td>

                                        <td className="admin-actions admin-actions-wrap">
                                            {status === "Pending" && (
                                                <>
                                                    <button
                                                        type="button"
                                                        onClick={() =>
                                                            startReview(item, "approve")
                                                        }
                                                        disabled={busy}
                                                    >
                                                        Approve
                                                    </button>

                                                    <button
                                                        type="button"
                                                        onClick={() =>
                                                            startReview(item, "hold")
                                                        }
                                                        disabled={busy}
                                                    >
                                                        Hold
                                                    </button>

                                                    <button
                                                        type="button"
                                                        className="danger"
                                                        onClick={() =>
                                                            startReview(item, "reject")
                                                        }
                                                        disabled={busy}
                                                    >
                                                        Reject
                                                    </button>
                                                </>
                                            )}

                                            {status === "OnHold" && (
                                                <>
                                                    <button
                                                        type="button"
                                                        onClick={() =>
                                                            startReview(item, "approve")
                                                        }
                                                        disabled={busy}
                                                    >
                                                        Approve
                                                    </button>

                                                    <button
                                                        type="button"
                                                        onClick={() =>
                                                            startReview(item, "resume")
                                                        }
                                                        disabled={busy}
                                                    >
                                                        Resume
                                                    </button>

                                                    <button
                                                        type="button"
                                                        className="danger"
                                                        onClick={() =>
                                                            startReview(item, "reject")
                                                        }
                                                        disabled={busy}
                                                    >
                                                        Reject
                                                    </button>
                                                </>
                                            )}
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>

                    {filtered.length === 0 && (
                        <p className="admin-empty">
                            No pending or on-hold applications.
                        </p>
                    )}
                </div>
            );
        }

        return null;
    };

    const title =
        sections.find(([key]) => key === activeSection)?.[1] ||
        "Overview";

    return (
        <div className="admin-dashboard">
            {/* Top navigation */}
            <header className="admin-topbar">
                <div className="admin-brand">
                    <span className="admin-brand-mark">S</span>

                    <div>
                        <strong>School Management</strong>
                        <small>Administration portal</small>
                    </div>
                </div>

                <div className="admin-user">
                    <span>Welcome, {session?.name || "Admin"}</span>
                </div>
            </header>

            <div className="admin-layout">
                {/* Sidebar */}
                <aside className="admin-sidebar">
                    <p className="admin-nav-label">WORKSPACE</p>

                    {sections.map(([key, label, icon]) => (
                        <button
                            type="button"
                            key={key}
                            className={activeSection === key ? "active" : ""}
                            onClick={() => navigateTo(key)}
                            aria-current={
                                activeSection === key ? "page" : undefined
                            }
                        >
                            <span className="admin-nav-icon" aria-hidden="true">
                                {icon}
                            </span>

                            <span className="admin-nav-text">{label}</span>

                            {key === "applications" && pending.length > 0 && (
                                <span className="admin-nav-badge">
                                    {pending.length}
                                </span>
                            )}
                        </button>
                    ))}


                    {/* Administrator account and logout */}
                    <div className="admin-sidebar-account">
                        <span className="admin-account-avatar">
                            {(session?.name || "A")
                                .charAt(0)
                                .toUpperCase()}
                        </span>

                        <div className="admin-account-details">
                            <strong>{session?.name || "Administrator"}</strong>
                            <small>
                                {session?.email || "Administrator account"}
                            </small>
                        </div>
                    </div>

                    <button
                        type="button"
                        className="admin-sidebar-logout"
                        onClick={onLogout}
                    >
                        <span aria-hidden="true">↪</span>
                        Sign out
                    </button>
                </aside>

                {/* Main content */}
                <main className="admin-main">
                    <div className="admin-page-heading">
                        <div>
                            <p className="admin-eyebrow">ADMINISTRATION</p>

                            <h1>
                                {activeSection === "overview"
                                    ? "Dashboard"
                                    : title}
                            </h1>

                            {activeSection !== "overview" && (
                                <p>
                                    {activeSection === "applications"
                                        ? "Review and process submitted teacher applications."
                                        : `Manage ${title.toLowerCase()} for your school.`}
                                </p>
                            )}
                        </div>

                        <button
                            type="button"
                            className="admin-refresh"
                            onClick={loadAll}
                            disabled={loading || busy}
                        >
                            ↻ Refresh data
                        </button>
                    </div>

                    {error && (
                        <div className="admin-alert error" role="alert">
                            {error}
                        </div>
                    )}

                    {notice && (
                        <div className="admin-alert success" role="status">
                            {notice}
                        </div>
                    )}

                    {/* Overview */}
                    {activeSection === "overview" ? (
                        <>
                            {/* School Overview banner */}
                            <section className="admin-panel admin-welcome-panel">
                                <div>
                                    <p className="admin-eyebrow">
                                        SCHOOL OVERVIEW
                                    </p>

                                    <h2>Welcome to your admin workspace</h2>

                                    <p>
                                        Use the navigation to review teacher
                                        applications, maintain student and teacher
                                        accounts, and manage academic records.
                                    </p>
                                </div>

                                <div className="admin-quick-actions">
                                    <button
                                        type="button"
                                        className="admin-action-primary"
                                        onClick={() =>
                                            navigateTo("applications")
                                        }
                                    >
                                        Review applications
                                    </button>

                                    <button
                                        type="button"
                                        className="admin-action-secondary"
                                        onClick={() => openCreate("student")}
                                    >
                                        Add a student
                                    </button>

                                    <button
                                        type="button"
                                        className="admin-action-secondary"
                                        onClick={() => openCreate("teacher")}
                                    >
                                        Add a teacher
                                    </button>
                                </div>
                            </section>

                            {/* Clickable statistics */}
                            <div className="admin-stat-grid">
                                <button
                                    type="button"
                                    className="admin-stat-card"
                                    aria-label="View active students"
                                    onClick={() => navigateTo("students")}
                                >
                                    <span>Active students</span>
                                    <strong>{students.length}</strong>
                                    <small>Registered student accounts</small>
                                    <span className="admin-stat-link">
                                        View students →
                                    </span>
                                </button>

                                <button
                                    type="button"
                                    className="admin-stat-card"
                                    aria-label="View active teachers"
                                    onClick={() => navigateTo("teachers")}
                                >
                                    <span>Active teachers</span>
                                    <strong>
                                        {teachers.filter(
                                            (teacher) =>
                                                read(
                                                    teacher,
                                                    "isActive",
                                                    "IsActive"
                                                ) === true
                                        ).length}
                                    </strong>
                                    <small>Active teacher accounts</small>
                                    <span className="admin-stat-link">
                                        View teachers →
                                    </span>
                                </button>

                                <button
                                    type="button"
                                    className="admin-stat-card"
                                    aria-label="Review pending applications"
                                    onClick={() => navigateTo("applications")}
                                >
                                    <span>Pending applications</span>
                                    <strong>{pending.length}</strong>
                                    <small>Awaiting review</small>
                                    <span className="admin-stat-link">
                                        Review applications →
                                    </span>
                                </button>

                                <button
                                    type="button"
                                    className="admin-stat-card"
                                    aria-label="View applications on hold"
                                    onClick={() => navigateTo("applications")}
                                >
                                    <span>Applications on hold</span>
                                    <strong>{onHold.length}</strong>
                                    <small>Paused for review</small>
                                    <span className="admin-stat-link">
                                        View applications →
                                    </span>
                                </button>

                                <button
                                    type="button"
                                    className="admin-stat-card"
                                    aria-label="View academic records"
                                    onClick={() => navigateTo("records")}
                                >
                                    <span>Academic records</span>
                                    <strong>{records.length}</strong>
                                    <small>Records for active students</small>
                                    <span className="admin-stat-link">
                                        View records →
                                    </span>
                                </button>
                            </div>

                            <p className="admin-footnote">
                                Counts reflect data returned by the current API.
                                Application counts include pending and on-hold
                                applications only; the API does not provide a
                                complete application history endpoint.
                            </p>
                        </>
                    ) : (
                        <section className="admin-panel">
                            <div className="admin-panel-heading">
                                <div>
                                    <h2>{title}</h2>

                                    <p>
                                        {activeSection === "applications"
                                            ? "Review and process submitted teacher applications."
                                            : "Search, review, and manage the available records."}
                                    </p>
                                </div>

                                {[
                                    "students",
                                    "teachers",
                                    "records",
                                ].includes(activeSection) && (
                                        <button
                                            type="button"
                                            className="admin-primary"
                                            onClick={() =>
                                                openCreate(
                                                    activeSection === "records"
                                                        ? "record"
                                                        : activeSection === "students"
                                                            ? "student"
                                                            : "teacher"
                                                )
                                            }
                                        >
                                            + Add{" "}
                                            {activeSection === "records"
                                                ? "record"
                                                : activeSection === "students"
                                                    ? "student"
                                                    : "teacher"}
                                        </button>
                                    )}
                            </div>

                            <div className="admin-toolbar">
                                <input
                                    value={search}
                                    onChange={(event) =>
                                        setSearch(event.target.value)
                                    }
                                    placeholder={`Search ${activeSection}...`}
                                    aria-label={`Search ${activeSection}`}
                                />

                                <span>{filtered.length} shown</span>
                            </div>

                            {loading ? (
                                <p className="admin-empty">
                                    Loading dashboard data...
                                </p>
                            ) : (
                                renderTable()
                            )}
                        </section>
                    )}

                    {loading && activeSection === "overview" && (
                        <p className="admin-loading">
                            Loading your dashboard...
                        </p>
                    )}
                </main>
            </div>

            {/* Modal forms */}
            {modal && (
                <div
                    className="admin-modal-backdrop"
                    onMouseDown={(event) => {
                        if (
                            event.target === event.currentTarget &&
                            !busy
                        ) {
                            setModal(null);
                        }
                    }}
                >
                    <section
                        className="admin-modal"
                        role="dialog"
                        aria-modal="true"
                        aria-labelledby="admin-modal-title"
                    >
                        <div className="admin-modal-heading">
                            <div>
                                <p className="admin-eyebrow">ADMIN ACTION</p>

                                <h2 id="admin-modal-title">
                                    {modal.kind === "applicationReview"
                                        ? `${modal.mode.charAt(0).toUpperCase() +
                                        modal.mode.slice(1)
                                        } application`
                                        : `${modal.mode === "create" ? "Add" : "Edit"
                                        } ${modal.kind === "record"
                                            ? "academic record"
                                            : modal.kind
                                        }`}
                                </h2>
                            </div>

                            <button
                                type="button"
                                className="admin-modal-close"
                                onClick={() => setModal(null)}
                                disabled={busy}
                                aria-label="Close dialog"
                            >
                                ×
                            </button>
                        </div>

                        {modal.kind === "applicationReview" ? (
                            <form onSubmit={submitReview}>
                                <p className="admin-review-summary">
                                    Reviewing application from{" "}
                                    <strong>
                                        {read(modal.item, "name", "Name")}
                                    </strong>
                                    .
                                </p>

                                <label className="admin-field admin-field-wide">
                                    <span>Review notes (optional)</span>

                                    <textarea
                                        rows="4"
                                        value={reviewNotes}
                                        onChange={(event) =>
                                            setReviewNotes(event.target.value)
                                        }
                                        placeholder="Add a note for this decision..."
                                    />
                                </label>

                                <div className="admin-modal-actions">
                                    <button
                                        type="button"
                                        onClick={() => setModal(null)}
                                        disabled={busy}
                                    >
                                        Cancel
                                    </button>

                                    <button
                                        type="submit"
                                        className="admin-primary"
                                        disabled={busy}
                                    >
                                        {busy
                                            ? "Saving..."
                                            : `Confirm ${modal.mode}`}
                                    </button>
                                </div>
                            </form>
                        ) : (
                            <form onSubmit={saveForm}>
                                <div className="admin-form-grid">
                                    {modal.kind === "student"
                                        ? renderStudentForm()
                                        : modal.kind === "teacher"
                                            ? renderTeacherForm()
                                            : renderRecordForm()}
                                </div>

                                {modal.kind === "record" &&
                                    modal.mode === "create" &&
                                    students.length === 0 && (
                                        <p className="admin-form-hint">
                                            There are no active students available.
                                            Add a student before creating an academic
                                            record.
                                        </p>
                                    )}

                                <div className="admin-modal-actions">
                                    <button
                                        type="button"
                                        onClick={() => setModal(null)}
                                        disabled={busy}
                                    >
                                        Cancel
                                    </button>

                                    <button
                                        type="submit"
                                        className="admin-primary"
                                        disabled={
                                            busy ||
                                            (modal.kind === "record" &&
                                                modal.mode === "create" &&
                                                students.length === 0)
                                        }
                                    >
                                        {busy ? "Saving..." : "Save changes"}
                                    </button>
                                </div>
                            </form>
                        )}
                    </section>
                </div>
            )}
        </div>
    );
}
