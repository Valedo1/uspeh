-- Схема БД системы анализа успеваемости "Успех" (PostgreSQL)

DROP TABLE IF EXISTS answers CASCADE;
DROP TABLE IF EXISTS test_attempts CASCADE;
DROP TABLE IF EXISTS questions CASCADE;
DROP TABLE IF EXISTS tests CASCADE;
DROP TABLE IF EXISTS students CASCADE;
DROP TABLE IF EXISTS groups CASCADE;

CREATE TABLE groups (
    id   SERIAL PRIMARY KEY,
    name TEXT NOT NULL UNIQUE
);

CREATE TABLE students (
    id            SERIAL PRIMARY KEY,
    full_name     TEXT NOT NULL,
    group_id      INT  NOT NULL REFERENCES groups(id),
    login         TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    role          TEXT NOT NULL DEFAULT 'Student'  -- 'Student' | 'Teacher'
);

CREATE TABLE tests (
    id    SERIAL PRIMARY KEY,
    title TEXT NOT NULL
);

CREATE TABLE questions (
    id             SERIAL PRIMARY KEY,
    test_id        INT  NOT NULL REFERENCES tests(id),
    text           TEXT NOT NULL,
    correct_answer TEXT NOT NULL
);

CREATE TABLE test_attempts (
    id          SERIAL PRIMARY KEY,
    student_id  INT NOT NULL REFERENCES students(id),
    test_id     INT NOT NULL REFERENCES tests(id),
    started_at  TIMESTAMP NOT NULL,
    finished_at TIMESTAMP NULL,
    score       INT NOT NULL DEFAULT 0           -- итоговый балл попытки, 0..100
);

CREATE TABLE answers (
    id          SERIAL PRIMARY KEY,
    attempt_id  INT NOT NULL REFERENCES test_attempts(id),
    question_id INT NOT NULL REFERENCES questions(id),
    given_answer TEXT NOT NULL,
    is_correct  BOOLEAN NOT NULL
);

CREATE INDEX ix_attempts_student ON test_attempts(student_id);
CREATE INDEX ix_attempts_test    ON test_attempts(test_id);
CREATE INDEX ix_answers_attempt  ON answers(attempt_id);
CREATE INDEX ix_answers_question ON answers(question_id);
