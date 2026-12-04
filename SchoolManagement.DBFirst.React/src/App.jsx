
import { useEffect, useMemo, useState } from 'react'
import axios from 'axios'
import './App.css'
import TeacherDashboard from "./Components/TeacherDashboard";
import AdminDashboard from "./Components/AdminDashboard";

const api = axios.create({
    baseURL: '/api',
})

// Automatically attach the saved JWT to protected API requests.
api.interceptors.request.use((config) => {
    try {
        const saved = localStorage.getItem('schoolSession')
        const currentSession = saved ? JSON.parse(saved) : null

        if (currentSession?.token) {
            config.headers.Authorization = `Bearer ${currentSession.token}`
        }
    } catch {
        localStorage.removeItem('schoolSession')
    }

    return config
})

function getResponseItems(data) {
    if (Array.isArray(data)) return data
    if (Array.isArray(data?.$values)) return data.$values
    if (Array.isArray(data?.items)) return data.items
    if (Array.isArray(data?.records)) return data.records
    if (Array.isArray(data?.data)) return data.data
    if (Array.isArray(data?.data?.$values)) return data.data.$values

    return []
}

function getErrorMessage(err, fallback) {
    return (
        err.response?.data?.message ||
        err.response?.data?.title ||
        err.response?.data?.detail ||
        fallback
    )
}

function formatDate(value) {
    if (!value) return 'Not available'

    const date = new Date(value)

    if (Number.isNaN(date.getTime())) return value

    return date.toLocaleDateString('en-IN', {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
    })
}

function App() {
    const [page, setPage] = useState('login')
    const [loading, setLoading] = useState(false)
    const [error, setError] = useState('')
    const [success, setSuccess] = useState('')

    const [session, setSession] = useState(() => {
        try {
            const saved = localStorage.getItem('schoolSession')
            return saved ? JSON.parse(saved) : null
        } catch {
            localStorage.removeItem('schoolSession')
            return null
        }
    })

    const [student, setStudent] = useState(null)
    const [academicRecords, setAcademicRecords] = useState([])
    const [dashboardLoading, setDashboardLoading] = useState(false)
    const [dashboardError, setDashboardError] = useState('')

    const [loginForm, setLoginForm] = useState({
        email: '',
        password: '',
    })

    const [studentForm, setStudentForm] = useState({
        name: '',
        dob: '',
        emailAddress: '',
        password: '',
        admissionNumber: '',
        class: '',
    })

    const [teacherForm, setTeacherForm] = useState({
        name: '',
        dob: '',
        email: '',
        password: '',
        employeeNumber: '',
        subject: '',
    })

    function updateForm(setter, field, value) {
        setter((previous) => ({ ...previous, [field]: value }))
    }

    function clearMessages() {
        setError('')
        setSuccess('')
    }

    // Load the Student profile and academic records after login.
    useEffect(() => {
        if (!session || session.role !== 'Student') return

        let cancelled = false

        async function loadStudentDashboard() {
            setDashboardLoading(true)
            setDashboardError('')

            const [profileResult, recordsResult] = await Promise.allSettled([
                api.get('/Students/me'),
                api.get('/AcademicRecords'),
            ])

            if (cancelled) return

            if (profileResult.status === 'fulfilled') {
                const responseData = profileResult.value.data
                setStudent(responseData?.student || responseData?.data || responseData)
            } else {
                setDashboardError(
                    getErrorMessage(
                        profileResult.reason,
                        'Unable to load your student profile.'
                    )
                )
            }

            if (recordsResult.status === 'fulfilled') {
                setAcademicRecords(getResponseItems(recordsResult.value.data))
            } else {
                setDashboardError((previous) =>
                    previous
                        ? `${previous} Academic records could not be loaded.`
                        : getErrorMessage(
                            recordsResult.reason,
                            'Unable to load academic records.'
                        )
                )
            }

            setDashboardLoading(false)
        }

        loadStudentDashboard()

        return () => {
            cancelled = true
        }
    }, [session])

    const performance = useMemo(() => {
        const totalMarks = academicRecords.reduce(
            (total, record) => total + Number(record.marksObtained || 0),
            0
        )

        const maximumMarks = academicRecords.reduce(
            (total, record) => total + Number(record.maximumMarks || 0),
            0
        )

        const percentage = maximumMarks > 0
            ? (totalMarks / maximumMarks) * 100
            : 0

        return {
            totalAssessments: academicRecords.length,
            totalMarks,
            maximumMarks,
            percentage,
        }
    }, [academicRecords])

    async function handleLogin(event) {
        event.preventDefault()
        clearMessages()
        setLoading(true)

        try {
            const response = await api.post('/Auth/login', loginForm)
            const user = response.data

            const newSession = {
                token: user.token,
                userId: user.userId,
                name: user.name,
                email: user.email,
                role: user.role,
                expiresAt: user.expiresAt,
            }

            localStorage.setItem('schoolSession', JSON.stringify(newSession))
            setSession(newSession)
        } catch (err) {
            setError(
                getErrorMessage(err, 'Login failed. Check your email and password.')
            )
        } finally {
            setLoading(false)
        }
    }

    async function handleStudentRegistration(event) {
        event.preventDefault()
        clearMessages()
        setLoading(true)

        try {
            await api.post('/Students', {
                name: studentForm.name,
                dob: studentForm.dob,
                email: studentForm.emailAddress,
                password: studentForm.password,
                admissionNumber: studentForm.admissionNumber,
                class: studentForm.class,
            })

            setSuccess('Registration successful! You can now log in.')

            setStudentForm({
                name: '',
                dob: '',
                emailAddress: '',
                password: '',
                admissionNumber: '',
                class: '',
            })

            setPage('login')
        } catch (err) {
            setError(
                getErrorMessage(err, 'Registration failed. Please check your details.')
            )
        } finally {
            setLoading(false)
        }
    }

    async function handleTeacherApplication(event) {
        event.preventDefault()
        clearMessages()
        setLoading(true)

        try {
            await api.post('/TeacherApplications', teacherForm)
            setSuccess('Your teacher application has been submitted for Admin review.')

            setTeacherForm({
                name: '',
                dob: '',
                email: '',
                password: '',
                employeeNumber: '',
                subject: '',
            })
        } catch (err) {
            setError(
                getErrorMessage(err, 'Application failed. Please check your details.')
            )
        } finally {
            setLoading(false)
        }
    }

    function handleLogout() {
        localStorage.removeItem('schoolSession')
        setSession(null)
        setStudent(null)
        setAcademicRecords([])
        setLoginForm({ email: '', password: '' })
        setPage('login')
        clearMessages()
        setDashboardError('')
    }

    // Student dashboard
    if (session?.role === 'Student') {
        const profile = student || {}

        const studentName =
            profile.name ||
            profile.studentName ||
            session.name ||
            'Student'

        const studentEmail =
            profile.emailAddress ||
            profile.email ||
            session.email ||
            'Not available'

        const admissionNumber =
            profile.admissionNumber ||
            profile.admissionNo ||
            'Not available'

        const studentClass =
            profile.class ||
            profile.className ||
            'Not available'

        return (
            <main className="dashboard-page student-dashboard">
                <header className="topbar">
                    <div className="brand">
                        <div className="brand-mark">S</div>
                        <div>
                            <strong>School Portal</strong>
                            <span>Management System</span>
                        </div>
                    </div>

                    <button
                        className="button button-outline"
                        onClick={handleLogout}
                    >
                        Sign out
                    </button>
                </header>

                <div className="student-dashboard-content">
                    <section className="student-welcome">
                        <div>
                            <p className="eyebrow">YOUR SCHOOL WORKSPACE</p>
                            <h1>Welcome, {studentName}</h1>
                            <p>
                                Here's an overview of your academic journey.
                            </p>
                        </div>

                        <div className="student-avatar">
                            {studentName.charAt(0).toUpperCase()}
                        </div>
                    </section>

                    {dashboardLoading && (
                        <div className="message">
                            Loading your student dashboard...
                        </div>
                    )}

                    {dashboardError && (
                        <div className="message error-message">
                            {dashboardError}
                        </div>
                    )}

                    <section className="student-section">
                        <div className="section-heading">
                            <div>
                                <p className="eyebrow">PERSONAL INFORMATION</p>
                                <h2>My Profile</h2>
                            </div>
                            <span className="student-role-label">Student account</span>
                        </div>

                        <div className="student-profile-grid">
                            <div className="student-info-card">
                                <span>Full name</span>
                                <strong>{studentName}</strong>
                            </div>

                            <div className="student-info-card">
                                <span>Email address</span>
                                <strong>{studentEmail}</strong>
                            </div>

                            <div className="student-info-card">
                                <span>Admission number</span>
                                <strong>{admissionNumber}</strong>
                            </div>

                            <div className="student-info-card">
                                <span>Class</span>
                                <strong>{studentClass}</strong>
                            </div>

                            <div className="student-info-card">
                                <span>Date of birth</span>
                                <strong>{formatDate(profile.dob || profile.dateOfBirth)}</strong>
                            </div>

                            <div className="student-info-card">
                                <span>Account role</span>
                                <strong>Student</strong>
                            </div>
                        </div>
                    </section>

                    <section className="student-section">
                        <div className="section-heading">
                            <div>
                                <p className="eyebrow">ACADEMIC OVERVIEW</p>
                                <h2>My Performance</h2>
                            </div>
                        </div>

                        <div className="student-stat-grid">
                            <div className="student-stat-card">
                                <span>Total assessments</span>
                                <strong>{performance.totalAssessments}</strong>
                            </div>

                            <div className="student-stat-card">
                                <span>Marks obtained</span>
                                <strong>
                                    {performance.totalMarks}
                                    <small> / {performance.maximumMarks}</small>
                                </strong>
                            </div>

                            <div className="student-stat-card">
                                <span>Overall percentage</span>
                                <strong>
                                    {performance.totalAssessments > 0
                                        ? `${performance.percentage.toFixed(1)}%`
                                        : '--'}
                                </strong>
                            </div>
                        </div>
                    </section>

                    <section className="student-section">
                        <div className="section-heading">
                            <div>
                                <p className="eyebrow">YOUR LEARNING PROGRESS</p>
                                <h2>Academic Records</h2>
                            </div>
                            <span className="record-count">
                                {academicRecords.length} records
                            </span>
                        </div>

                        {academicRecords.length === 0 && !dashboardLoading ? (
                            <div className="student-empty-state">
                                <div className="empty-icon">+</div>
                                <h3>No academic records yet</h3>
                                <p>
                                    Your academic assessments will appear here
                                    when they are added by your teacher.
                                </p>
                            </div>
                        ) : (
                            <div className="student-table-wrapper">
                                <table className="student-records-table">
                                    <thead>
                                        <tr>
                                            <th>Subject</th>
                                            <th>Assessment</th>
                                            <th>Marks</th>
                                            <th>Academic year</th>
                                            <th>Remarks</th>
                                        </tr>
                                    </thead>

                                    <tbody>
                                        {academicRecords.map((record, index) => (
                                            <tr key={record.recordId || record.id || index}>
                                                <td>{record.subject || 'Not available'}</td>
                                                <td>{record.assessmentName || 'Not available'}</td>
                                                <td>
                                                    <strong>
                                                        {record.marksObtained ?? 0}
                                                        {' / '}
                                                        {record.maximumMarks ?? 0}
                                                    </strong>
                                                </td>
                                                <td>{record.academicYear || 'Not available'}</td>
                                                <td>{record.remarks || '-'}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        )}
                    </section>

                    <footer className="student-footer">
                        School Management System | Your learning journey matters.
                    </footer>
                </div>
            </main>
        )
    }

    // Teacher dashboard
    if (session?.role === 'Teacher') {
        return (
            <TeacherDashboard
                session={session}
                onLogout={handleLogout}
            />
        )
    }

    // Admin dashboard
    if (session?.role === 'Admin') {
        return (
            <AdminDashboard
                session={session}
                onLogout={handleLogout}
            />
        )
    }

    // Unknown authenticated roles should not receive the login screen.
    if (session) {
        return (
            <main className="dashboard-page">
                <header className="topbar">
                    <div className="brand">
                        <div className="brand-mark">S</div>
                        <div>
                            <strong>School Portal</strong>
                            <span>Management System</span>
                        </div>
                    </div>

                    <button
                        className="button button-outline"
                        onClick={handleLogout}
                    >
                        Sign out
                    </button>
                </header>

                <section className="welcome-card">
                    <p className="eyebrow">ACCOUNT ACCESS</p>
                    <h1>Welcome, {session.name || 'User'}</h1>
                    <p>
                        Your account role ({session.role}) does not have a
                        configured dashboard.
                    </p>
                    <button
                        className="button button-primary"
                        onClick={handleLogout}
                    >
                        Sign out
                    </button>
                </section>
            </main>
        )
    }

    // Login, Student registration and Teacher application screens.
    return (
        <main className="auth-page">
            <section className="intro-panel">
                <div className="intro-content">
                    <div className="brand brand-light">
                        <div className="brand-mark">S</div>
                        <div>
                            <strong>School Portal</strong>
                            <span>Management System</span>
                        </div>
                    </div>

                    <div className="intro-copy">
                        <p className="eyebrow">LEARN | GROW | ACHIEVE</p>
                        <h1>One place for your school community.</h1>
                        <p>
                            A simple, secure portal for students, teachers, and
                            administrators to manage everyday school activities.
                        </p>
                    </div>

                    <div className="intro-footer">
                        <span>Secure access</span>
                        <span>Role-based accounts</span>
                        <span>Academic records</span>
                    </div>
                </div>
            </section>

            <section className="form-panel">
                <div className="form-container">
                    <div className="mobile-brand brand">
                        <div className="brand-mark">S</div>
                        <div>
                            <strong>School Portal</strong>
                            <span>Management System</span>
                        </div>
                    </div>

                    <div className="form-heading">
                        <p className="eyebrow">WELCOME</p>
                        <h2>
                            {page === 'login' && 'Sign in to your account'}
                            {page === 'student' && 'Student registration'}
                            {page === 'teacher' && 'Teacher application'}
                        </h2>
                        <p>
                            {page === 'login' && 'Enter your account details to continue.'}
                            {page === 'student' && 'Create your student account.'}
                            {page === 'teacher' && 'Submit your details for Admin approval.'}
                        </p>
                    </div>

                    <div className="tabs" role="tablist" aria-label="Account options">
                        <button
                            className={page === 'login' ? 'tab active' : 'tab'}
                            onClick={() => { setPage('login'); clearMessages() }}
                            type="button"
                        >
                            Login
                        </button>

                        <button
                            className={page === 'student' ? 'tab active' : 'tab'}
                            onClick={() => { setPage('student'); clearMessages() }}
                            type="button"
                        >
                            Student
                        </button>

                        <button
                            className={page === 'teacher' ? 'tab active' : 'tab'}
                            onClick={() => { setPage('teacher'); clearMessages() }}
                            type="button"
                        >
                            Teacher
                        </button>
                    </div>

                    {error && <div className="message error-message">{error}</div>}
                    {success && <div className="message success-message">{success}</div>}

                    {page === 'login' && (
                        <form onSubmit={handleLogin} className="form">
                            <label>
                                Email address
                                <input
                                    type="email"
                                    value={loginForm.email}
                                    onChange={(e) => updateForm(setLoginForm, 'email', e.target.value)}
                                    placeholder="you@example.com"
                                    autoComplete="email"
                                    required
                                />
                            </label>

                            <label>
                                Password
                                <input
                                    type="password"
                                    value={loginForm.password}
                                    onChange={(e) => updateForm(setLoginForm, 'password', e.target.value)}
                                    placeholder="Enter your password"
                                    autoComplete="current-password"
                                    required
                                />
                            </label>

                            <button className="button button-primary" disabled={loading}>
                                {loading ? 'Signing in...' : 'Sign in'}
                            </button>
                        </form>
                    )}

                    {page === 'student' && (
                        <form onSubmit={handleStudentRegistration} className="form">
                            <label>
                                Full name
                                <input
                                    value={studentForm.name}
                                    onChange={(e) => updateForm(setStudentForm, 'name', e.target.value)}
                                    placeholder="Enter your full name"
                                    required
                                />
                            </label>

                            <label>
                                Date of birth
                                <input
                                    type="date"
                                    value={studentForm.dob}
                                    onChange={(e) => updateForm(setStudentForm, 'dob', e.target.value)}
                                    required
                                />
                            </label>

                            <label>
                                Email address
                                <input
                                    type="email"
                                    value={studentForm.emailAddress}
                                    onChange={(e) => updateForm(setStudentForm, 'emailAddress', e.target.value)}
                                    placeholder="you@example.com"
                                    required
                                />
                            </label>

                            <label>
                                Password
                                <input
                                    type="password"
                                    value={studentForm.password}
                                    onChange={(e) => updateForm(setStudentForm, 'password', e.target.value)}
                                    placeholder="Create a password"
                                    autoComplete="new-password"
                                    required
                                />
                            </label>

                            <label>
                                Admission number
                                <input
                                    value={studentForm.admissionNumber}
                                    onChange={(e) => updateForm(setStudentForm, 'admissionNumber', e.target.value)}
                                    placeholder="Enter admission number"
                                    required
                                />
                            </label>

                            <label>
                                Class
                                <input
                                    value={studentForm.class}
                                    onChange={(e) => updateForm(setStudentForm, 'class', e.target.value)}
                                    placeholder="Example: Grade 8"
                                    required
                                />
                            </label>

                            <button className="button button-primary" disabled={loading}>
                                {loading ? 'Creating account...' : 'Register as student'}
                            </button>

                            <p className="form-hint">
                                Student access is assigned automatically during registration.
                            </p>
                        </form>
                    )}

                    {page === 'teacher' && (
                        <form onSubmit={handleTeacherApplication} className="form">
                            <label>
                                Full name
                                <input
                                    value={teacherForm.name}
                                    onChange={(e) => updateForm(setTeacherForm, 'name', e.target.value)}
                                    placeholder="Enter your full name"
                                    required
                                />
                            </label>

                            <label>
                                Date of birth
                                <input
                                    type="date"
                                    value={teacherForm.dob}
                                    onChange={(e) => updateForm(setTeacherForm, 'dob', e.target.value)}
                                    required
                                />
                            </label>

                            <label>
                                Email address
                                <input
                                    type="email"
                                    value={teacherForm.email}
                                    onChange={(e) => updateForm(setTeacherForm, 'email', e.target.value)}
                                    placeholder="you@example.com"
                                    required
                                />
                            </label>

                            <label>
                                Password
                                <input
                                    type="password"
                                    value={teacherForm.password}
                                    onChange={(e) => updateForm(setTeacherForm, 'password', e.target.value)}
                                    placeholder="Create a password"
                                    autoComplete="new-password"
                                    required
                                />
                            </label>

                            <label>
                                Employee number
                                <input
                                    value={teacherForm.employeeNumber}
                                    onChange={(e) => updateForm(setTeacherForm, 'employeeNumber', e.target.value)}
                                    placeholder="Enter employee number"
                                    required
                                />
                            </label>

                            <label>
                                Subject
                                <input
                                    value={teacherForm.subject}
                                    onChange={(e) => updateForm(setTeacherForm, 'subject', e.target.value)}
                                    placeholder="Example: Mathematics"
                                    required
                                />
                            </label>

                            <button className="button button-primary" disabled={loading}>
                                {loading ? 'Submitting...' : 'Submit application'}
                            </button>

                            <p className="form-hint">
                                You can sign in as a teacher after an administrator approves
                                your application.
                            </p>
                        </form>
                    )}

                    <p className="copyright">
                        School Management System | Secure account access
                    </p>
                </div>
            </section>
        </main>
    )
}

export default App
