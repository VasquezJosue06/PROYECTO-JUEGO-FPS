mergeInto(LibraryManager.library, {
    $FPS_MiradaWeb: {
        canvas: null,
        habilitada: false,
        esperarQueSuelte: false,
        modoAlternativo: false,
        disparoPresionado: false,
        disparoPendiente: false,
        solicitud: 0,
        esperandoRespuesta: false,
        giroEnBorde: 0,
        x: 0,
        y: 0,

        limpiarDelta: function () {
            this.x = 0;
            this.y = 0;
        },

        iniciar: function (canvas) {
            if (this.canvas || !canvas) return;
            this.canvas = canvas;
            var captura = this;
            var documento = canvas.ownerDocument;

            canvas.addEventListener("mousedown", function (evento) {
                if (!captura.habilitada) return;
                var bloqueado = documento.pointerLockElement === canvas;
                if (evento.button === 0 && (bloqueado || captura.modoAlternativo)) {
                    if (!captura.esperarQueSuelte) {
                        captura.disparoPresionado = true;
                        captura.disparoPendiente = true;
                    }
                    return;
                }
                var reintentar = evento.button === 1 && captura.modoAlternativo && !bloqueado;
                if (evento.button !== 0 && !reintentar) return;
                if (reintentar) evento.preventDefault();

                captura.esperarQueSuelte = !reintentar;
                captura.limpiarDelta();
                canvas.focus({ preventScroll: true });

                var intento = ++captura.solicitud;
                captura.esperandoRespuesta = true;
                function activarAlternativa() {
                    if (captura.habilitada && captura.solicitud === intento &&
                        documento.pointerLockElement !== canvas) {
                        captura.esperandoRespuesta = false;
                        captura.modoAlternativo = true;
                        captura.limpiarDelta();
                    }
                }

                // El navegador exige que la solicitud ocurra dentro del gesto del usuario.
                try {
                    if (!canvas.requestPointerLock) {
                        activarAlternativa();
                        return;
                    }
                    var solicitud = canvas.requestPointerLock();
                    if (solicitud && solicitud.catch) solicitud.catch(activarAlternativa);
                } catch (error) {
                    activarAlternativa();
                }
            }, true);

            documento.addEventListener("mouseup", function (evento) {
                if (evento.button !== 0) return;
                captura.esperarQueSuelte = false;
                captura.disparoPresionado = false;
            }, true);

            documento.addEventListener("mousemove", function (evento) {
                if (!captura.habilitada) return;
                if (documento.pointerLockElement !== canvas) {
                    if (!captura.modoAlternativo || evento.target !== canvas) return;
                    var rect = canvas.getBoundingClientRect();
                    // El iframe puede mostrar solo una parte del canvas de Unity.
                    var bordeIzquierdo = Math.max(0, rect.left);
                    var bordeDerecho = Math.min(documento.documentElement.clientWidth, rect.right);
                    var zona = Math.min(40, (bordeDerecho - bordeIzquierdo) * 0.12);
                    var izquierda = Math.max(0, zona - (evento.clientX - bordeIzquierdo));
                    var derecha = Math.max(0, zona - (bordeDerecho - evento.clientX));
                    captura.giroEnBorde = zona > 0
                        ? Math.max(-1, Math.min(1, (derecha - izquierda) / zona))
                        : 0;
                }
                captura.x += evento.movementX || 0;
                captura.y -= evento.movementY || 0;
            }, true);

            canvas.addEventListener("mouseleave", function () {
                if (captura.modoAlternativo) captura.limpiarEntrada();
            });

            documento.addEventListener("pointerlockerror", function () {
                if (captura.habilitada && captura.esperandoRespuesta && documento.pointerLockElement !== canvas) {
                    captura.esperandoRespuesta = false;
                    captura.modoAlternativo = true;
                    captura.limpiarDelta();
                }
            });

            documento.addEventListener("pointerlockchange", function () {
                captura.limpiarEntrada();
                if (documento.pointerLockElement === canvas) {
                    captura.esperandoRespuesta = false;
                    captura.modoAlternativo = false;
                    if (!captura.habilitada) captura.liberar();
                } else {
                    captura.esperarQueSuelte = false;
                }
            }, true);
            documento.defaultView.addEventListener("blur", function () { captura.liberar(); });
        },

        limpiarEntrada: function () {
            this.limpiarDelta();
            this.giroEnBorde = 0;
            this.disparoPresionado = false;
            this.disparoPendiente = false;
        },

        liberar: function () {
            this.limpiarEntrada();
            this.solicitud++;
            this.esperandoRespuesta = false;
            this.modoAlternativo = false;
            this.esperarQueSuelte = false;
            var documento = this.canvas && this.canvas.ownerDocument;
            if (documento && documento.pointerLockElement === this.canvas && documento.exitPointerLock)
                documento.exitPointerLock();
        }
    },

    FPS_WebHabilitarCaptura__deps: ["$FPS_MiradaWeb"],
    FPS_WebHabilitarCaptura: function (habilitar) {
        FPS_MiradaWeb.iniciar(Module["canvas"]);
        FPS_MiradaWeb.habilitada = habilitar !== 0;
        if (!FPS_MiradaWeb.habilitada) FPS_MiradaWeb.liberar();
    },

    FPS_WebLeerMirada__deps: ["$FPS_MiradaWeb"],
    FPS_WebLeerMirada: function (salidaX, salidaY, segundos) {
        var captura = FPS_MiradaWeb;
        var canvas = captura.canvas;
        var modo = 0;
        if (captura.habilitada && canvas) {
            if (canvas.ownerDocument.pointerLockElement === canvas) modo = 1;
            else if (captura.modoAlternativo) modo = 2;
        }
        // El cursor puede quedarse quieto en el borde mientras la cámara sigue girando.
        var giroContinuo = modo === 2 ? captura.giroEnBorde * 1000 * segundos : 0;
        HEAPF32[salidaX >> 2] = modo ? captura.x + giroContinuo : 0;
        HEAPF32[salidaY >> 2] = modo ? captura.y : 0;
        captura.limpiarDelta();
        var disparando = modo && (captura.disparoPresionado || captura.disparoPendiente);
        captura.disparoPendiente = false;
        return modo | (disparando ? 4 : 0);
    }
});
