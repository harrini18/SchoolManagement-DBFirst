
import { useCallback, useEffect, useMemo, useState } from 'react';
import axios from 'axios';
import './TeacherDashboard.css';

const api = axios.create({ baseURL: '/api' });

api.interceptors.request.use((config) => {
    try {
        const savedSession = JSON.parse(localStorage.getItem('schoolSession') || '{}');
        if (savedSession.token) {
            config.headers.Authorization = `Bearer ${savedSession.token}`;
        }
    } catch {
        // Leave the request unchanged if there is no saved session.
    }
    return config;
});

function getItems(data) {
    if (Array.isArray(data)) return data;
    if (Array.isArray(data?.$values)) return data.$values;
    if (Array.isArray(data?.items)) return data.items;
    if (Array.isArray(data?.data)) return data.data;
    if (Array.isArray(data?.data?.$values)) return data.data.$values;
    return [];
}

function value(item, ...keys) {
    for (const key of keys) {
        if (item?.[key] !== undefined && item?.[key] !== null) {
            return item[key];
        }
    }
    return '';
}

function getError(error) {
    const data = error?.response?.data;
    if (typeof data === 'string') return data;
    return data?.message || data?.title || data?.errors
        ? JSON.stringify(data.errors || data.message || data.title)
        : error?.message || 'Something went wrong. Please try again.';
}

const emptyForm = {
    studentId: '',
    subject: '',
    assessmentName: '',
    marksObtained: '',
    maximumMarks: '100',
    academicYear: '',
    remarks: '',
};

export default function TeacherDashboard({ session, onLogout }) {
    const [students, setStudents] = useState([]);
    const [records, setRecords] = useState([]);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState('');
    const [success, setSuccess] = useState('');
    const [form, setForm] = useState(emptyForm);
    const [editingId, setEditingId] = useState(null);
    const [showForm, setShowForm] = useState(false);

    const teacherName =
        session?.name || session?.fullName || session?.email || 'Teacher';

    const loadDashboard = useCallback(async () => {
        setLoading(true);
        setError('');

        try {
            const [studentResponse, recordResponse] = await Promise.all([
                api.get('/Students'),
                api.get('/AcademicRecords'),
            ]);

            setStudents(getItems(studentResponse.data));
            setRecords(getItems(recordResponse.data));
        } catch (requestError) {
            setError(getError(requestError));
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        void Promise.resolve().then(() => loadDashboard());
    }, [loadDashboard]);

    const totalStudents = students.length;
    const totalRecords = records.length;

    const averagePercentage = useMemo(() => {
        if (!records.length) return 0;

        const totals = records.reduce(
            (result, record) => {
                result.obtained += Number(value(record, 'marksObtained', 'MarksObtained')) || 0;
                result.maximum += Number(value(record, 'maximumMarks', 'MaximumMarks')) || 0;
                return result;
            },
            { obtained: 0, maximum: 0 }
        );

        return totals.maximum
            ? ((totals.obtained / totals.maximum) * 100).toFixed(1)
            : 0;
    }, [records]);

    function updateForm(event) {
        const { name, value: fieldValue } = event.target;
        setForm((current) => ({ ...current, [name]: fieldValue }));
    }

    function openCreateForm() {
        setEditingId(null);
        setForm(emptyForm);
        setError('');
        setSuccess('');
        setShowForm(true);
    }

    function openEditForm(record) {
        setEditingId(value(record, 'recordId', 'RecordId', 'id', 'Id'));
        setForm({
            studentId: String(value(record, 'studentId', 'StudentId')),
            subject: value(record, 'subject', 'Subject'),
            assessmentName: value(record, 'assessmentName', 'AssessmentName'),
            marksObtained: String(value(record, 'marksObtained', 'MarksObtained')),
            maximumMarks: String(value(record, 'maximumMarks', 'MaximumMarks') || 100),
            academicYear: value(record, 'academicYear', 'AcademicYear'),
            remarks: value(record, 'remarks', 'Remarks'),
        });
        setError('');
        setSuccess('');
        setShowForm(true);
    }

    function closeForm() {
        setShowForm(false);
        setEditingId(null);
        setForm(emptyForm);
    }

    async function submitRecord(event) {
        event.preventDefault();
        setError('');
        setSuccess('');

        const obtained = Number(form.marksObtained);
        const maximum = Number(form.maximumMarks);

        if (!form.studentId || !form.subject.trim() || !form.assessmentName.trim()) {
            setError('Please complete the student, subject and assessment fields.');
            return;
        }

        if (!Number.isFinite(obtained) || !Number.isFinite(maximum) ||
            maximum <= 0 || obtained < 0 || obtained > maximum) {
            setError('Enter valid marks. Obtained marks must be between 0 and maximum marks.');
            return;
        }

        const payload = {
            studentId: Number(form.studentId),
            subject: form.subject.trim(),
            assessmentName: form.assessmentName.trim(),
            marksObtained: obtained,
            maximumMarks: maximum,
            academicYear: form.academicYear.trim(),
            remarks: form.remarks.trim(),
        };

        setSaving(true);

        try {
            if (editingId !== null && editingId !== '') {
                await api.put(`/AcademicRecords/${editingId}`, payload);
                setSuccess('Academic record updated successfully.');
            } else {
                await api.post('/AcademicRecords', payload);
                setSuccess('Academic record created successfully.');
            }

            closeForm();
            await loadDashboard();
        } catch (requestError) {
            setError(getError(requestError));
        } finally {
            setSaving(false);
        }
    }

    async function deleteRecord(record) {
        const recordId = value(record, 'recordId', 'RecordId', 'id', 'Id');
        if (!recordId) {
            setError('This record does not contain a record ID.');
            return;
        }

        if (!window.confirm('Are you sure you want to delete this academic record?')) {
            return;
        }

        setError('');
        setSuccess('');

        try {
            await api.delete(`/AcademicRecords/${recordId}`);
            setSuccess('Academic record deleted successfully.');
            await loadDashboard();
        } catch (requestError) {
            setError(getError(requestError));
        }
    }

    return (
        <main className="teacher-dashboard">
            <header className="teacher-topbar">
                <div className="teacher-brand">
                    <span className="teacher-brand-mark">S</span>
                    <div>
                        <strong>School Portal</strong>
                        <small>Teacher Workspace</small>
                    </div>
                </div>
                <button className="teacher-logout" onClick={onLogout}>
                    Sign out
                </button>
            </header>

            <div className="teacher-content">
                <section className="teacher-welcome">
                    <div>
                        <p className="teacher-eyebrow">YOUR TEACHING WORKSPACE</p>
                        <h1>Welcome, {teacherName}</h1>
                        <p>Manage your students and the academic records you create.</p>
                    </div>
                    <div className="teacher-avatar">
                        {String(teacherName).charAt(0).toUpperCase()}
                    </div>
                </section>

                {error && <div className="teacher-alert teacher-alert-error">{error}</div>}
                {success && <div className="teacher-alert teacher-alert-success">{success}</div>}

                <section className="teacher-stat-grid">
                    <article className="teacher-stat-card">
                        <span>STUDENTS</span>
                        <strong>{loading ? '—' : totalStudents}</strong>
                        <small>Students available to you</small>
                    </article>
                    <article className="teacher-stat-card">
                        <span>MY ACADEMIC RECORDS</span>
                        <strong>{loading ? '—' : totalRecords}</strong>
                        <small>Records created by you</small>
                    </article>
                    <article className="teacher-stat-card">
                        <span>AVERAGE PERFORMANCE</span>
                        <strong>{loading ? '—' : `${averagePercentage}%`}</strong>
                        <small>Across your available records</small>
                    </article>
                </section>

                <section className="teacher-section">
                    <div className="teacher-section-heading">
                        <div>
                            <p className="teacher-eyebrow">STUDENT DIRECTORY</p>
                            <h2>My Students</h2>
                        </div>
                        <span className="teacher-count">{students.length} students</span>
                    </div>

                    {loading ? (
                        <p className="teacher-message">Loading students...</p>
                    ) : students.length === 0 ? (
                        <p className="teacher-message">No students are currently available.</p>
                    ) : (
                        <div className="teacher-table-wrap">
                            <table className="teacher-table">
                                <thead>
                                    <tr>
                                        <th>Student</th>
                                        <th>Admission No.</th>
                                        <th>Class</th>
                                        <th>Email</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {students.map((student, index) => (
                                        <tr key={value(student, 'studentId', 'StudentId', 'id', 'Id') || index}>
                                            <td>{value(student, 'name', 'Name')}</td>
                                            <td>{value(student, 'admissionNumber', 'AdmissionNumber')}</td>
                                            <td>{value(student, 'class', 'Class', 'className', 'ClassName')}</td>
                                            <td>{value(student, 'emailAddress', 'EmailAddress', 'email', 'Email')}</td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    )}
                </section>

                <section className="teacher-section">
                    <div className="teacher-section-heading">
                        <div>
                            <p className="teacher-eyebrow">ACADEMIC MANAGEMENT</p>
                            <h2>My Academic Records</h2>
                            <p className="teacher-section-subtitle">
                                Create and manage the records you are permitted to edit.
                            </p>
                        </div>
                        <button className="teacher-primary-button" onClick={openCreateForm}>
                            + Add record
                        </button>
                    </div>

                    {loading ? (
                        <p className="teacher-message">Loading academic records...</p>
                    ) : records.length === 0 ? (
                        <div className="teacher-empty">
                            <span>✦</span>
                            <h3>No academic records yet</h3>
                            <p>Create your first academic record for a student.</p>
                        </div>
                    ) : (
                        <div className="teacher-table-wrap">
                            <table className="teacher-table">
                                <thead>
                                    <tr>
                                        <th>Student</th>
                                        <th>Subject</th>
                                        <th>Assessment</th>
                                        <th>Marks</th>
                                        <th>Academic Year</th>
                                        <th>Actions</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {records.map((record, index) => {
                                        const recordId = value(record, 'recordId', 'RecordId', 'id', 'Id');
                                        const obtained = value(record, 'marksObtained', 'MarksObtained');
                                        const maximum = value(record, 'maximumMarks', 'MaximumMarks');

                                        return (
                                            <tr key={recordId || index}>
                                                <td>{value(record, 'studentName', 'StudentName') || 'Student'}</td>
                                                <td>{value(record, 'subject', 'Subject')}</td>
                                                <td>{value(record, 'assessmentName', 'AssessmentName')}</td>
                                                <td>{obtained} / {maximum}</td>
                                                <td>{value(record, 'academicYear', 'AcademicYear')}</td>
                                                <td>
                                                    <div className="teacher-row-actions">
                                                        <button onClick={() => openEditForm(record)}>Edit</button>
                                                        <button className="teacher-delete" onClick={() => deleteRecord(record)}>
                                                            Delete
                                                        </button>
                                                    </div>
                                                </td>
                                            </tr>
                                        );
                                    })}
                                </tbody>
                            </table>
                        </div>
                    )}
                </section>

                <footer className="teacher-footer">
                    School Portal · Teacher Workspace
                </footer>
            </div>

            {showForm && (
                <div className="teacher-modal-backdrop">
                    <section className="teacher-modal" role="dialog" aria-modal="true">
                        <div className="teacher-modal-heading">
                            <div>
                                <p className="teacher-eyebrow">ACADEMIC MANAGEMENT</p>
                                <h2>{editingId ? 'Edit Academic Record' : 'Create Academic Record'}</h2>
                            </div>
                            <button className="teacher-modal-close" onClick={closeForm} aria-label="Close">
                                ×
                            </button>
                        </div>

                        <form onSubmit={submitRecord}>
                            <label>
                                Student
                                <select name="studentId" value={form.studentId} onChange={updateForm} required>
                                    <option value="">Select a student</option>
                                    {students.map((student, index) => {
                                        const id = value(student, 'studentId', 'StudentId');
                                        return (
                                            <option key={id || index} value={id}>
                                                {value(student, 'name', 'Name')} — {value(student, 'admissionNumber', 'AdmissionNumber')}
                                            </option>
                                        );
                                    })}
                                </select>
                            </label>

                            <div className="teacher-form-grid">
                                <label>
                                    Subject
                                    <input name="subject" value={form.subject} onChange={updateForm} required />
                                </label>
                                <label>
                                    Assessment name
                                    <input name="assessmentName" value={form.assessmentName} onChange={updateForm} required />
                                </label>
                                <label>
                                    Marks obtained
                                    <input name="marksObtained" type="number" min="0" step="any" value={form.marksObtained} onChange={updateForm} required />
                                </label>
                                <label>
                                    Maximum marks
                                    <input name="maximumMarks" type="number" min="1" step="any" value={form.maximumMarks} onChange={updateForm} required />
                                </label>
                                <label className="teacher-full-field">
                                    Academic year
                                    <input name="academicYear" value={form.academicYear} onChange={updateForm} placeholder="e.g. 2026-2027" />
                                </label>
                                <label className="teacher-full-field">
                                    Remarks
                                    <textarea name="remarks" rows="3" value={form.remarks} onChange={updateForm} />
                                </label>
                            </div>

                            <div className="teacher-modal-actions">
                                <button type="button" className="teacher-secondary-button" onClick={closeForm}>
                                    Cancel
                                </button>
                                <button type="submit" className="teacher-primary-button" disabled={saving}>
                                    {saving ? 'Saving...' : editingId ? 'Update record' : 'Create record'}
                                </button>
                            </div>
                        </form>
                    </section>
                </div>
            )}
        </main>
    );
}
